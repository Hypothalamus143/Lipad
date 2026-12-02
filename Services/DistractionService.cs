using Lipad.Models.Realtime;
using Microsoft.JSInterop;

namespace Lipad.Services;

public class DistractionService : IAsyncDisposable
{
    private readonly IJSRuntime _js;
    private DotNetObjectReference<DistractionService>? _dotNetRef;
    private CancellationTokenSource? _graceCts;

    public DistractionMonitorState State { get; } = new();
    public bool IsMonitoring { get; private set; }
    public bool SuppressFocusChecks { get; set; }

    public event Action? OnStateChanged;
    public event Func<Task>? OnPenaltyTriggered;

    public DistractionService(IJSRuntime js)
    {
        _js = js;
    }

    public async Task StartMonitoringAsync()
    {
        if (IsMonitoring) return;
        IsMonitoring = true;
        State.IsTabActive = true;
        State.IsInGracePeriod = false;
        State.PenaltyAppliedForCurrentAbsence = false;

        _dotNetRef = DotNetObjectReference.Create(this);
        await _js.InvokeVoidAsync("lipadInterop.registerVisibilityListener", _dotNetRef);
    }

    public async Task StopMonitoringAsync()
    {
        IsMonitoring = false;
        SuppressFocusChecks = false;
        _graceCts?.Cancel();
        State.IsInGracePeriod = false;
        await _js.InvokeVoidAsync("lipadInterop.unregisterVisibilityListener");
        _dotNetRef?.Dispose();
        _dotNetRef = null;
    }

    [JSInvokable]
    public void OnBrowserVisibilityChanged(bool isVisible)
    {
        if (!IsMonitoring || SuppressFocusChecks || State.IsTabActive == isVisible) return;

        State.IsTabActive = isVisible;

        if (!isVisible)
        {
            State.LeftTabAtUtc = DateTime.UtcNow;
            State.IsInGracePeriod = true;
            State.GraceSecondsRemaining = 5;
            State.PenaltyAppliedForCurrentAbsence = false;
            _ = RunGraceCountdownAsync();
        }
        else
        {
            _graceCts?.Cancel();
            State.IsInGracePeriod = false;
            State.LeftTabAtUtc = null;
            State.PenaltyAppliedForCurrentAbsence = false;
        }

        OnStateChanged?.Invoke();
    }

    private async Task RunGraceCountdownAsync()
    {
        _graceCts?.Cancel();
        _graceCts = new CancellationTokenSource();
        var token = _graceCts.Token;

        try
        {
            while (State.GraceSecondsRemaining > 0 && !token.IsCancellationRequested)
            {
                await Task.Delay(1000, token);
                State.GraceSecondsRemaining--;
                OnStateChanged?.Invoke();
            }

            if (!token.IsCancellationRequested && !State.IsTabActive && !State.PenaltyAppliedForCurrentAbsence)
            {
                State.IsInGracePeriod = false;
                State.PenaltyAppliedForCurrentAbsence = true;
                OnStateChanged?.Invoke();

                if (OnPenaltyTriggered != null)
                    await OnPenaltyTriggered.Invoke();
            }
        }
        catch (TaskCanceledException) { }
    }

    public async ValueTask DisposeAsync()
    {
        await StopMonitoringAsync();
    }
}