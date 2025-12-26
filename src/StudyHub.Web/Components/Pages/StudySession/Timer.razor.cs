using Microsoft.AspNetCore.Components;

namespace StudyHub.Web.Components.Pages.StudySession;

public partial class Timer
{
    [Parameter]
    public TimeSpan ElapsedTime { get; set; } = TimeSpan.Zero;

    [Parameter]
    public TimeSpan EstimatedTime { get; set; } = TimeSpan.Zero;

    [Parameter]
    public bool ShowEstimated { get; set; } = true;

    [Parameter]
    public EventCallback OnStartClicked { get; set; }

    [Parameter]
    public EventCallback OnPauseClicked { get; set; }

    [Parameter]
    public EventCallback OnResumeClicked { get; set; }

    [Parameter]
    public EventCallback OnStopClicked { get; set; }

    [Parameter]
    public EventCallback OnResetClicked { get; set; }

    [Parameter]
    public EventCallback<TimerStateEnum> OnTimerStateChanged { get; set; }

    public bool IsRunning { get; private set; } = false;
    public bool IsPaused { get; private set; } = false;

    public async Task Start()
    {
        IsRunning = true;
        IsPaused = false;
        await OnStartClicked.InvokeAsync();
        await OnTimerStateChanged.InvokeAsync(TimerStateEnum.Running);
    }

    public async Task Pause()
    {
        if (!IsRunning) return;

        IsRunning = false;
        IsPaused = true;
        await OnPauseClicked.InvokeAsync();
        await OnTimerStateChanged.InvokeAsync(TimerStateEnum.Paused);
    }

    public async Task Resume()
    {
        if (!IsPaused) return;

        IsRunning = true;
        IsPaused = false;
        await OnResumeClicked.InvokeAsync();
        await OnTimerStateChanged.InvokeAsync(TimerStateEnum.Running);
    }

    public async Task Stop()
    {
        IsRunning = false;
        IsPaused = false;
        await OnStopClicked.InvokeAsync();
        await OnTimerStateChanged.InvokeAsync(TimerStateEnum.Stopped);
    }

    public async Task Reset()
    {
        IsRunning = false;
        IsPaused = false;
        await OnResetClicked.InvokeAsync();
        await OnTimerStateChanged.InvokeAsync(TimerStateEnum.Reset);
    }

    private string FormatTime(TimeSpan time)
    {
        return $"{(int)time.TotalMinutes:D2}:{time.Seconds:D2}";
    }

    private double GetProgressPercentage()
    {
        if (EstimatedTime.TotalSeconds == 0) return 0;
        return Math.Min(100, (ElapsedTime.TotalSeconds / EstimatedTime.TotalSeconds) * 100);
    }

    ValueTask IAsyncDisposable.DisposeAsync()
    {
        return ValueTask.CompletedTask;
    }
}