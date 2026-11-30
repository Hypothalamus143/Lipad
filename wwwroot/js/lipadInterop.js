window.lipadInterop = {
    _visibilityHandler: null,
    _blurHandler: null,
    _focusHandler: null,
    _focusTimer: null,
    _lastActiveState: true,
    _audioPlayers: {},
    _wb: null,

    // --- TAB & WINDOW VISIBILITY (Distraction Mode) ---
    registerVisibilityListener: function (dotNetRef) {
        this.unregisterVisibilityListener();
        this._lastActiveState = (document.visibilityState === 'visible') && document.hasFocus();

        const evaluateFocus = () => {
            clearTimeout(this._focusTimer);
            this._focusTimer = setTimeout(() => {
                const isActive = (document.visibilityState === 'visible') && document.hasFocus();
                if (isActive !== this._lastActiveState) {
                    this._lastActiveState = isActive;
                    dotNetRef.invokeMethodAsync('OnBrowserVisibilityChanged', isActive);
                }
            }, 50);
        };

        this._visibilityHandler = evaluateFocus;
        this._blurHandler = evaluateFocus;
        this._focusHandler = evaluateFocus;

        document.addEventListener('visibilitychange', this._visibilityHandler);
        window.addEventListener('blur', this._blurHandler);
        window.addEventListener('focus', this._focusHandler);
    },

    unregisterVisibilityListener: function () {
        clearTimeout(this._focusTimer);
        if (this._visibilityHandler) {
            document.removeEventListener('visibilitychange', this._visibilityHandler);
            this._visibilityHandler = null;
        }
        if (this._blurHandler) {
            window.removeEventListener('blur', this._blurHandler);
            this._blurHandler = null;
        }
        if (this._focusHandler) {
            window.removeEventListener('focus', this._focusHandler);
            this._focusHandler = null;
        }
    },

    // --- AMBIENT AUDIO ---
    playAudio: function (id, src, volume) {
        if (!this._audioPlayers[id]) {
            const audio = new Audio(src);
            audio.loop = true;
            this._audioPlayers[id] = audio;
        }
        this._audioPlayers[id].volume = volume;
        this._audioPlayers[id].play().catch(() => {});
    },

    pauseAudio: function (id) {
        if (this._audioPlayers[id]) {
            this._audioPlayers[id].pause();
        }
    },

    setAudioVolume: function (id, volume) {
        if (this._audioPlayers[id]) {
            this._audioPlayers[id].volume = volume;
        }
    },

    // --- COLLABORATIVE WHITEBOARD ---
    initWhiteboard: function (canvasId, dotNetRef) {
        const canvas = document.getElementById(canvasId);
        if (!canvas) return;

        const ctx = canvas.getContext('2d');
        ctx.fillStyle = '#FFFFFF';
        ctx.fillRect(0, 0, canvas.width, canvas.height);

        const state = {
            canvas,
            ctx,
            dotNetRef,
            isDrawing: false,
            color: '#1E293B',
            width: 3,
            mode: 'Draw',
            buffer: [],
            lastFlush: 0
        };

        const getPos = (e) => {
            const rect = canvas.getBoundingClientRect();
            const scaleX = canvas.width / rect.width;
            const scaleY = canvas.height / rect.height;
            return {
                x: (e.clientX - rect.left) * scaleX,
                y: (e.clientY - rect.top) * scaleY
            };
        };

        const drawSegment = (points, color, width) => {
            if (points.length < 2) return;
            ctx.save();
            ctx.strokeStyle = color;
            ctx.lineWidth = width;
            ctx.lineCap = 'round';
            ctx.lineJoin = 'round';
            ctx.beginPath();
            ctx.moveTo(points[0].x, points[0].y);
            for (let i = 1; i < points.length; i++) {
                ctx.lineTo(points[i].x, points[i].y);
            }
            ctx.stroke();
            ctx.restore();
        };

        const flushBuffer = () => {
            if (state.buffer.length >= 2) {
                const activeColor = state.mode === 'Erase' ? '#FFFFFF' : state.color;
                const activeWidth = state.mode === 'Erase' ? state.width * 3 : state.width;
                const lastPoint = state.buffer[state.buffer.length - 1];

                dotNetRef.invokeMethodAsync(
                    'OnLocalStrokeCaptured',
                    state.mode,
                    activeColor,
                    activeWidth,
                    state.buffer
                );
                state.buffer = [lastPoint];
            }
            state.lastFlush = performance.now();
        };

        canvas.onpointerdown = (e) => {
            canvas.setPointerCapture(e.pointerId);
            state.isDrawing = true;
            const pos = getPos(e);
            state.buffer = [pos];
            state.lastFlush = performance.now();
        };

        canvas.onpointermove = (e) => {
            if (!state.isDrawing) return;
            const pos = getPos(e);
            const prev = state.buffer[state.buffer.length - 1];
            state.buffer.push(pos);

            const activeColor = state.mode === 'Erase' ? '#FFFFFF' : state.color;
            const activeWidth = state.mode === 'Erase' ? state.width * 3 : state.width;
            drawSegment([prev, pos], activeColor, activeWidth);

            if (performance.now() - state.lastFlush > 50 || state.buffer.length >= 12) {
                flushBuffer();
            }
        };

        const stopDrawing = () => {
            if (!state.isDrawing) return;
            state.isDrawing = false;
            flushBuffer();
            state.buffer = [];
        };

        canvas.onpointerup = stopDrawing;
        canvas.onpointercancel = stopDrawing;

        this._wb = state;
    },

    setWhiteboardTool: function (mode, color, width) {
        if (!this._wb) return;
        this._wb.mode = mode;
        this._wb.color = color;
        this._wb.width = width;
    },

    applyRemoteStroke: function (action, color, width, points) {
        if (!this._wb) return;
        const { ctx, canvas } = this._wb;

        if (action === 'Clear') {
            ctx.fillStyle = '#FFFFFF';
            ctx.fillRect(0, 0, canvas.width, canvas.height);
            return;
        }

        if (!points || points.length < 2) return;
        ctx.save();
        ctx.strokeStyle = color;
        ctx.lineWidth = width;
        ctx.lineCap = 'round';
        ctx.lineJoin = 'round';
        ctx.beginPath();
        ctx.moveTo(points[0].x, points[0].y);
        for (let i = 1; i < points.length; i++) {
            ctx.lineTo(points[i].x, points[i].y);
        }
        ctx.stroke();
        ctx.restore();
    },

    clearWhiteboard: function () {
        if (!this._wb) return;
        const { ctx, canvas } = this._wb;
        ctx.fillStyle = '#FFFFFF';
        ctx.fillRect(0, 0, canvas.width, canvas.height);
    },

    exportWhiteboardPng: function () {
        if (!this._wb) return '';
        return this._wb.canvas.toDataURL('image/png');
    },

    exportWhiteboardForSync: function () {
        if (!this._wb) return '';
        return this._wb.canvas.toDataURL('image/webp', 0.8);
    },

    drawImageUrl: function (imageUrl) {
        if (!this._wb || !imageUrl) return;
        const { ctx, canvas } = this._wb;
        const img = new Image();
        img.crossOrigin = 'anonymous';
        img.onload = () => {
            ctx.fillStyle = '#FFFFFF';
            ctx.fillRect(0, 0, canvas.width, canvas.height);
            ctx.drawImage(img, 0, 0, canvas.width, canvas.height);
        };
        img.src = imageUrl;
    }
};