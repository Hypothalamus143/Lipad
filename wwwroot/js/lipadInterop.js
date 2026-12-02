window.lipadInterop = {
    _visibilityHandler: null,
    _blurHandler: null,
    _focusHandler: null,
    _focusTimer: null,
    _lastActiveState: true,
    _audioPlayers: {},
    _wb: null,
    _voice: null,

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

    // --- WEBRTC AUDIO-ONLY CABIN INTERCOM ---
    joinVoice: async function (dotNetRef, myUserId) {
        this.leaveVoice();

        try {
            const stream = await navigator.mediaDevices.getUserMedia({
                audio: {
                    echoCancellation: true,
                    noiseSuppression: true,
                    autoGainControl: true
                },
                video: false
            });

            stream.getAudioTracks().forEach(t => t.enabled = false);

            this._voice = {
                dotNetRef,
                myUserId,
                localStream: stream,
                peers: {}
            };

            return true;
        } catch (err) {
            console.warn('Microphone access error:', err);
            return false;
        }
    },

    setVoiceMuted: function (muted) {
        if (!this._voice || !this._voice.localStream) return;
        this._voice.localStream.getAudioTracks().forEach(t => t.enabled = !muted);
    },

    _createPeerEntry: function (remoteUserId) {
        if (!this._voice) return null;
        if (this._voice.peers[remoteUserId]) return this._voice.peers[remoteUserId];

        const pc = new RTCPeerConnection({
            iceServers: [
                { urls: 'stun:stun.l.google.com:19302' },
                { urls: 'stun:stun1.l.google.com:19302' }
            ]
        });

        const audioEl = document.createElement('audio');
        audioEl.autoplay = true;
        audioEl.playsInline = true;
        audioEl.style.display = 'none';
        document.body.appendChild(audioEl);

        const entry = {
            pc,
            audioEl,
            makingOffer: false,
            ignoreOffer: false,
            polite: this._voice.myUserId.localeCompare(remoteUserId) < 0,
            pendingIceCandidates: []
        };

        this._voice.localStream.getTracks().forEach(track => {
            pc.addTrack(track, this._voice.localStream);
        });

        pc.ontrack = (event) => {
            console.log(`Received remote audio track from ${remoteUserId}`);
            if (event.streams && event.streams[0]) {
                audioEl.srcObject = event.streams[0];
            } else {
                const ms = new MediaStream([event.track]);
                audioEl.srcObject = ms;
            }
            audioEl.play().catch(err => console.warn('Audio autoplay blocked:', err));
        };

        pc.onicecandidate = (event) => {
            if (event.candidate && this._voice) {
                this._voice.dotNetRef.invokeMethodAsync(
                    'SendVoiceSignal',
                    'ice',
                    remoteUserId,
                    null,
                    JSON.stringify(event.candidate)
                );
            }
        };

        pc.onconnectionstatechange = () => {
            console.log(`Voice peer ${remoteUserId} state:`, pc.connectionState);
            if (pc.connectionState === 'failed' || pc.connectionState === 'closed') {
                this._removeVoicePeer(remoteUserId);
            }
        };

        this._voice.peers[remoteUserId] = entry;
        return entry;
    },

    _flushPendingIce: async function (entry) {
        if (!entry || !entry.pc.remoteDescription) return;
        while (entry.pendingIceCandidates.length > 0) {
            const candidate = entry.pendingIceCandidates.shift();
            try {
                await entry.pc.addIceCandidate(candidate);
            } catch (err) {
                if (!entry.ignoreOffer) console.warn('Buffered ICE candidate error:', err);
            }
        }
    },

    _connectVoicePeer: async function (remoteUserId, sendOffer) {
        const entry = this._createPeerEntry(remoteUserId);
        if (!entry || !sendOffer) return;

        try {
            entry.makingOffer = true;
            const offer = await entry.pc.createOffer();
            await entry.pc.setLocalDescription(offer);

            if (this._voice) {
                await this._voice.dotNetRef.invokeMethodAsync(
                    'SendVoiceSignal',
                    'offer',
                    remoteUserId,
                    JSON.stringify(entry.pc.localDescription),
                    null
                );
            }
        } catch (err) {
            console.warn('Create voice offer error:', err);
        } finally {
            entry.makingOffer = false;
        }
    },

    handleVoiceSignal: async function (type, senderUserId, sdpJson, candidateJson) {
        if (!this._voice) return;

        if (type === 'leave-voice') {
            this._removeVoicePeer(senderUserId);
            return;
        }

        if (type === 'join-voice') {
            // Always destroy any stale peer connection from before a refresh
            this._removeVoicePeer(senderUserId);

            const iAmInitiator = this._voice.myUserId.localeCompare(senderUserId) < 0;
            if (iAmInitiator) {
                await this._connectVoicePeer(senderUserId, true);
            } else {
                await this._voice.dotNetRef.invokeMethodAsync(
                    'SendVoiceSignal',
                    'voice-here',
                    senderUserId,
                    null,
                    null
                );
            }
            return;
        }

        if (type === 'voice-here') {
            this._removeVoicePeer(senderUserId);
            await this._connectVoicePeer(senderUserId, true);
            return;
        }

        const entry = this._createPeerEntry(senderUserId);
        if (!entry) return;
        const pc = entry.pc;

        try {
            if (type === 'offer' && sdpJson) {
                const description = JSON.parse(sdpJson);
                const offerCollision = entry.makingOffer || pc.signalingState !== 'stable';
                entry.ignoreOffer = !entry.polite && offerCollision;
                if (entry.ignoreOffer) return;

                await pc.setRemoteDescription(description);
                await this._flushPendingIce(entry);

                const answer = await pc.createAnswer();
                await pc.setLocalDescription(answer);

                await this._voice.dotNetRef.invokeMethodAsync(
                    'SendVoiceSignal',
                    'answer',
                    senderUserId,
                    JSON.stringify(pc.localDescription),
                    null
                );
            } else if (type === 'answer' && sdpJson) {
                const description = JSON.parse(sdpJson);
                if (pc.signalingState === 'have-local-offer') {
                    await pc.setRemoteDescription(description);
                    await this._flushPendingIce(entry);
                }
            } else if (type === 'ice' && candidateJson) {
                const candidate = JSON.parse(candidateJson);
                if (pc.remoteDescription && pc.remoteDescription.type) {
                    try {
                        await pc.addIceCandidate(candidate);
                    } catch (err) {
                        if (!entry.ignoreOffer) console.warn('ICE candidate error:', err);
                    }
                } else {
                    entry.pendingIceCandidates.push(candidate);
                }
            }
        } catch (err) {
            console.warn('Voice signal handling error:', err);
        }
    },

    _removeVoicePeer: function (remoteUserId) {
        if (!this._voice || !this._voice.peers[remoteUserId]) return;
        const entry = this._voice.peers[remoteUserId];
        try { entry.pc.close(); } catch {}
        if (entry.audioEl && entry.audioEl.parentNode) {
            entry.audioEl.parentNode.removeChild(entry.audioEl);
        }
        delete this._voice.peers[remoteUserId];
    },

    leaveVoice: function () {
        if (!this._voice) return;
        for (const peerId of Object.keys(this._voice.peers)) {
            this._removeVoicePeer(peerId);
        }
        if (this._voice.localStream) {
            this._voice.localStream.getTracks().forEach(t => t.stop());
        }
        this._voice = null;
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