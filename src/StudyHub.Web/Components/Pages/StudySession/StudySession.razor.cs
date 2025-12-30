
using Microsoft.AspNetCore.Components;
using StudyHub.Services;
using StudyHub.Domain.Repetition;

namespace StudyHub.Web.Components.Pages.StudySession
{
    public partial class StudySession : IAsyncDisposable
    {
        [Inject]
        private SessionService sessionService { get; set; } = null!;
        
        [Inject]
        private TimerService timerService { get; set; } = null!;

        [Inject]
        private LibraryService libraryService { get; set; } = null!;
        
        private SessionEntry currentEntry = null!;
        private List<SessionEntry> entriesToStudy = new List<SessionEntry>();
        private List<StudyEntry> allLibraryEntries = new List<StudyEntry>();
        private bool isLoading = true;
        private string? errorMessage;
        private TimeSpan currentEntryTimer = TimeSpan.Zero;
        private int completedCount = 0;
        private TimeSpan totalEstimatedTime = TimeSpan.Zero;
        private TimeSpan remainingTime = TimeSpan.Zero;
        private bool isLibraryModalVisible = false;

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

                await sessionService.ResetDailyRepeatFlags();

                // Load entries that are due for today
                var entries = await sessionService.GetEntriesForToday();
                var allEntries = await sessionService.GetAllSessionEntries();

                // Load all library entries for the preview modal
                allLibraryEntries = (await libraryService.GetEntries()).ToList();

                // Include completed items from today even if they don't pass the spaced repetition filter
                var completedToday = allEntries.Where(e => 
                    e.LastStudiedDate == DateOnly.FromDateTime(DateTime.Today) && e.RepeatedToday
                ).ToList();
                
                var entriesToShow = entries.ToList();
                foreach (var completed in completedToday)
                {
                    if (!entriesToShow.Any(e => e.EntryId == completed.EntryId))
                    {
                        entriesToShow.Add(completed);
                    }
                }

                entriesToStudy = entriesToShow;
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
                entry.LastStudiedDate = DateOnly.FromDateTime(System.DateTime.Today);
                entry.RepetitionCount += 1;
                entry.RepeatedToday = true;
                await sessionService.UpdateEntry(entry);

            }
            catch (Exception ex)
            {
                errorMessage = $"Error updating entry: {ex.Message}";
            }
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

            sessionService.MarkAsCompleted(currentEntry, adjustedTime);

            await sessionService.UpdateEntry(currentEntry);

            await sessionService.UpdateEstimatedTime(currentEntry.EntryId, adjustedTime);
            
            // Trigger magic celebration particles
            if (magicCompletionComponent != null)
            {
                await magicCompletionComponent.TriggerCelebration();
            }
            
            UpdateStats();
            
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
        return entriesToStudy.Where(e => 
            (e.Status == SessionStatus.NotStarted || e.Status == SessionStatus.ReviewAgain) 
            || e.ExtraRepeatCount > 0  // Include items marked for extra repeat
        ).ToList();
    }

    private List<SessionEntry> GetCompletedItems()
    {
        var completedItems = entriesToStudy.Where(e => 
            e.LastStudiedDate == DateOnly.FromDateTime(DateTime.Today) && e.RepeatedToday
        ).ToList();

        // Ensure StudyEntry references are populated for display
        foreach (var item in completedItems)
        {
            if (item.StudyEntry == null)
            {
                var libraryEntry = allLibraryEntries.FirstOrDefault(e => e.Id == item.EntryId);
                if (libraryEntry != null)
                {
                    item.StudyEntry = libraryEntry;
                }
            }
        }

        return completedItems;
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

    private async Task OnExtraRepeatToggle((SessionEntry entry, bool isChecked) data)
    {
        var (entry, isChecked) = data;
        
        try
        {
            Console.WriteLine($"[PARENT] OnExtraRepeatToggle called - EntryId: {entry.EntryId}, isChecked: {isChecked}");
            
            // Find the actual entry object in our list to ensure we have the right reference
            var entryToUpdate = entriesToStudy.FirstOrDefault(e => e.EntryId == entry.EntryId);
            
            if (entryToUpdate != null)
            {
                // Update existing entry
                entryToUpdate.ExtraRepeatCount = isChecked ? 1 : 0;
                Console.WriteLine($"[PARENT] Updating existing entry - Id: {entry.EntryId}, ExtraRepeatCount: {entryToUpdate.ExtraRepeatCount}");
                await sessionService.UpdateEntry(entryToUpdate);
                Console.WriteLine($"[PARENT] Entry saved to file");
            }
            else
            {
                // Create new SessionEntry for this library entry if it doesn't exist
                Console.WriteLine($"[PARENT] Creating new SessionEntry for EntryId: {entry.EntryId}");
                
                // Get the actual StudyEntry from library entries
                var libraryEntry = allLibraryEntries.FirstOrDefault(e => e.Id == entry.EntryId);
                if (libraryEntry == null)
                {
                    Console.WriteLine($"[PARENT] ERROR: Library entry not found for EntryId: {entry.EntryId}");
                    return;
                }
                
                var newEntry = new SessionEntry
                {
                    Id = entriesToStudy.Count > 0 ? entriesToStudy.Max(e => e.Id) + 1 : 1,
                    EntryId = entry.EntryId,
                    ExtraRepeatCount = isChecked ? 1 : 0,
                    Status = SessionStatus.NotStarted,
                    RepetitionCount = 0,
                    RepeatedToday = false,
                    LastStudiedDate = default,
                    StudyEntry = libraryEntry
                };
                
                entriesToStudy.Add(newEntry);
                Console.WriteLine($"[PARENT] New SessionEntry created and added to entriesToStudy");
                await sessionService.UpdateEntry(newEntry);
                Console.WriteLine($"[PARENT] New entry saved to file");
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[PARENT] ERROR in OnExtraRepeatToggle: {ex.Message}");
        }
    }

    private void ToggleLibraryModal()
    {
        isLibraryModalVisible = !isLibraryModalVisible;
    }

    private async Task CloseLibraryModal()
    {
        isLibraryModalVisible = false;
        await InvokeAsync(StateHasChanged);
    }

    private async Task OnSaveCompleted()
    {
        Console.WriteLine($"[PARENT] OnSaveCompleted called - reloading shelf");
        // Reload entries to get fresh data from file with updated ExtraRepeatCount
        var entries = await sessionService.GetEntriesForToday();
        var allEntries = await sessionService.GetAllSessionEntries();
        
        // Include completed items from today even if they don't pass the spaced repetition filter
        var completedToday = allEntries.Where(e => 
            e.LastStudiedDate == DateOnly.FromDateTime(DateTime.Today) && e.RepeatedToday
        ).ToList();
        
        var entriesToShow = entries.ToList();
        Console.WriteLine(entriesToShow.Count);
        foreach (var completed in completedToday)
        {
            if (!entriesToShow.Any(e => e.EntryId == completed.EntryId))
            {
                entriesToShow.Add(completed);
            }
        }
        
        entriesToStudy = entriesToShow;
        Console.WriteLine($"[PARENT] Reloaded {entriesToStudy.Count} entries after save");
        totalEstimatedTime = sessionService.GetTotalEstimatedTime(entriesToStudy);
        UpdateStats();
        await InvokeAsync(StateHasChanged);
        Console.WriteLine($"[PARENT] Shelf refreshed with newly added items");
    }
}}