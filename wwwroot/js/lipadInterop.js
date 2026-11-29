window.lipadInterop = {
    _visibilityHandler: null,
    _audioPlayers: {},

    registerVisibilityListener: function (dotNetRef) {
        this.unregisterVisibilityListener();
        this._visibilityHandler = () => {
            dotNetRef.invokeMethodAsync('OnBrowserVisibilityChanged', document.visibilityState === 'visible');
        };
        document.addEventListener('visibilitychange', this._visibilityHandler);
    },

    unregisterVisibilityListener: function () {
        if (this._visibilityHandler) {
            document.removeEventListener('visibilitychange', this._visibilityHandler);
            this._visibilityHandler = null;
        }
    },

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
    }
};