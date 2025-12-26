
using Microsoft.AspNetCore.Components;
using StudyHub.Services;

namespace StudyHub.Web.Components.Pages.StudySession
{
    public partial class StudySession : IAsyncDisposable
    {
        [Inject]
        private SessionService sessionService { get; set; } = null!;
        
        [Inject]
        private TimerService timerService { get; set; } = null!;
        
        private SessionEntry currentEntry = null!;
        private List<SessionEntry> entriesToStudy = new List<SessionEntry>();
        private bool isLoading = true;
        private string? errorMessage;
        private TimeSpan currentEntryTimer = TimeSpan.Zero;
        private int completedCount = 0;
        private TimeSpan totalEstimatedTime = TimeSpan.Zero;
        private TimeSpan remainingTime = TimeSpan.Zero;

        // Modal state for confirming completion
        private bool showCompleteModal = false;
        private TimeSpan originalElapsedTime = TimeSpan.Zero;
        private TimeSpan adjustedTime = TimeSpan.Zero;

        // Magic completion component reference
        private MagicCompletion? magicCompletionComponent;

        protected override async Task OnInitializedAsync()
        {
            try
            {
                isLoading = true;
                errorMessage = null;

                sessionService.ResetDailyRepeatFlags();

                var entries = await sessionService.GetEntriesForToday();
                entriesToStudy = entries.ToList();

                totalEstimatedTime = sessionService.GetTotalEstimatedTime(entriesToStudy);
                UpdateStats();

                if (entriesToStudy.Count > 0)
                {
                    await SelectEntry(entriesToStudy[0]);
                }

                // Subscribe to timer tick events
                timerService.OnTimerTick += OnTimerTick;
            }
            catch (Exception ex)
            {
                errorMessage = $"Error loading study session: {ex.Message}";
            }
            finally
            {
                isLoading = false;
            }
        }

        async ValueTask IAsyncDisposable.DisposeAsync()
        {
            if (timerService != null)
            {
                timerService.OnTimerTick -= OnTimerTick;
                await ((IAsyncDisposable)timerService).DisposeAsync();
            }
        }

        private async Task MarkAsStudied(SessionEntry entry)
        {
            try
            {
                // Update the entry's repetition data
                entry.LastStudiedDate = System.DateTime.Today;
                entry.RepetitionCount += 1;
                entry.NextStudyDate = CalculateNextStudyDate(entry);
                entry.RepeatedToday = true;
                await sessionService.UpdateEntry(entry);

            }
            catch (Exception ex)
            {
                errorMessage = $"Error updating entry: {ex.Message}";
            }
        }

        private DateTime CalculateNextStudyDate(SessionEntry entry)
        {
            // Simple spaced repetition algorithm (can be improved)
            return DateTime.Today.AddDays(Math.Pow(2, entry.RepetitionCount));
        }
        private async Task SelectEntry(SessionEntry entry)
        {
            if (entry != null)
            {
                currentEntry = entry;
                
                // Reset timer service for new entry
                await timerService.Reset();
                currentEntryTimer = TimeSpan.Zero;
                
                StateHasChanged();
            }
        }
        private async Task MarkAsCompleted()
        {
            if (currentEntry == null) return;

            // Stop the timer
            await timerService.Stop();

            // Set up modal with elapsed time + 1 minute buffer
            originalElapsedTime = currentEntryTimer;
            adjustedTime = currentEntryTimer.Add(TimeSpan.FromMinutes(1));
            showCompleteModal = true;

            StateHasChanged();
        }

        private async Task OnConfirmComplete()
        {
            if (currentEntry == null) return;

            // Mark as completed and update estimated time
            sessionService.MarkAsCompleted(currentEntry, adjustedTime);
            
            // Persist changes to session.json
            await sessionService.UpdateEntry(currentEntry);
            
            // Update library with new estimated time
            await sessionService.UpdateEstimatedTime(currentEntry.EntryId, adjustedTime);
            
            // Trigger magic celebration particles
            if (magicCompletionComponent != null)
            {
                await magicCompletionComponent.TriggerCelebration();
            }
            
            UpdateStats();
            
            // Close modal and move to next item
            showCompleteModal = false;
            await MoveToNextItem();
        }

        private async Task OnCancelComplete()
        {
            showCompleteModal = false;
            // Resume timer if user cancels
            await timerService.Resume();
            StateHasChanged();
        }

        private async Task OnAdjustTime(TimeSpan newTime)
        {
            adjustedTime = newTime;
            await InvokeAsync(StateHasChanged);
        }

        private async Task SkipItem()
        {
            await MoveToNextItem();
        }

    private async Task MoveToNextItem()
    {
        var nextItem = entriesToStudy.FirstOrDefault(e => e.Status == SessionStatus.NotStarted);
        if (nextItem != null)
        {
            await SelectEntry(nextItem);
        }
        else
        {
            // No more items to study - game over screen will handle null check
            await timerService.Reset();
            currentEntryTimer = TimeSpan.Zero;
        }
    }

private void UpdateStats()
    {
        completedCount = sessionService.GetCompletedCount(entriesToStudy);
        remainingTime = sessionService.GetRemainingEstimatedTime(entriesToStudy);
    }

    private List<SessionEntry> GetReviewItems()
    {
        return entriesToStudy.Where(e => e.Status == SessionStatus.NotStarted || e.Status == SessionStatus.ReviewAgain).ToList();
    }

    private List<SessionEntry> GetCompletedItems()
    {
        return entriesToStudy.Where(e => e.Status == SessionStatus.Completed).ToList();
    }

    private double GetProgressPercentage()
    {
        if (entriesToStudy.Count == 0) return 0;
        return (completedCount * 100.0) / entriesToStudy.Count;
    }

    private string FormatTime(TimeSpan time)
    {
        return $"{(int)time.TotalHours:D2}:{time.Minutes:D2}:{time.Seconds:D2}";
    }

    private void OnTimerStateChanged(TimerStateEnum state)
    {
        // Timer state changed callback - can be used for additional logic if needed
    }

    private async Task OnTimerTick(TimeSpan elapsed)
    {
        currentEntryTimer = elapsed;
        await InvokeAsync(StateHasChanged);
    }

    private async Task StartTimer()
    {
        await timerService.Start();
    }

    private async Task PauseTimer()
    {
        await timerService.Pause();
    }

    private async Task ResumeTimer()
    {
        await timerService.Resume();
    }

    private async Task StopTimer()
    {
        await timerService.Stop();
    }

    private async Task ResetTimer()
    {
        await timerService.Reset();
    }

    private void ConfirmEndSession()
    {
        // TODO: Add confirmation dialog if needed
    }
    }
}