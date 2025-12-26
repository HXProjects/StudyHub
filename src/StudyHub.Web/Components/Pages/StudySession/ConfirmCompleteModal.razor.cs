using Microsoft.AspNetCore.Components;

namespace StudyHub.Web.Components.Pages.StudySession;

public partial class ConfirmCompleteModal
{
    [Parameter]
    public bool IsVisible { get; set; } = false;

    [Parameter]
    public TimeSpan OriginalElapsedTime { get; set; } = TimeSpan.Zero;

    [Parameter]
    public TimeSpan AdjustedTime { get; set; } = TimeSpan.Zero;

    [Parameter]
    public EventCallback OnConfirm { get; set; }

    [Parameter]
    public EventCallback OnCancel { get; set; }

    [Parameter]
    public EventCallback<TimeSpan> OnAdjustTime { get; set; }

    private string FormatTime(TimeSpan time)
    {
        return $"{(int)time.TotalMinutes:D2}:{time.Seconds:D2}";
    }

    private async Task IncrementMinute()
    {
        var newTime = AdjustedTime.Add(TimeSpan.FromMinutes(1));
        await OnAdjustTime.InvokeAsync(newTime);
    }

    private async Task DecrementMinute()
    {
        // Prevent going below 1 minute
        if (AdjustedTime.TotalSeconds > 60)
        {
            var newTime = AdjustedTime.Subtract(TimeSpan.FromMinutes(1));
            await OnAdjustTime.InvokeAsync(newTime);
        }
    }
}
