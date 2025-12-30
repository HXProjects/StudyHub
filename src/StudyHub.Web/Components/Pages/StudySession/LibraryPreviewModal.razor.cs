using Microsoft.AspNetCore.Components;
using StudyHub.Domain.Repetition;

namespace StudyHub.Web.Components.Pages.StudySession;

public partial class LibraryPreviewModal
{
    [Parameter]
    public bool IsVisible { get; set; } = false;

    [Parameter]
    public List<StudyEntry> AllLibraryEntries { get; set; } = new();

    [Parameter]
    public List<SessionEntry> SessionEntries { get; set; } = new();

    [Parameter]
    public EventCallback<(SessionEntry entry, bool isChecked)> OnExtraRepeatChanged { get; set; }

    [Parameter]
    public EventCallback OnSaveCompleted { get; set; }

    [Parameter]
    public EventCallback OnClose { get; set; }

    public List<StudyEntry> DisplayEntries => AllLibraryEntries ?? new();

    // Track which entries are checked
    private Dictionary<int, bool> checkedState = new();
    private bool initialized = false;
    private bool previousIsVisible = false;

    protected override void OnParametersSet()
    {
        // Only react when visibility actually changes
        if (IsVisible != previousIsVisible)
        {
            previousIsVisible = IsVisible;
            
            if (IsVisible && !initialized)
            {
                initialized = true;
                checkedState.Clear();
                if (SessionEntries != null)
                {
                    foreach (var entry in SessionEntries)
                    {
                        checkedState[entry.EntryId] = entry.ExtraRepeatCount > 0;
                    }
                }
                Console.WriteLine($"[MODAL] Opened - Loaded {checkedState.Count} checked entries from SessionEntries");
            }
            else if (!IsVisible && initialized)
            {
                // Allow reinitialization when modal opens again (will reload from updated file)
                initialized = false;
                Console.WriteLine($"[MODAL] Closed - Ready to reload from file next time");
            }
        }
    }

    public async Task SaveChanges()
    {
        Console.WriteLine($"========== SAVE CLICKED ==========");
        Console.WriteLine($"SessionEntries count: {SessionEntries?.Count}");
        Console.WriteLine($"AllLibraryEntries count: {AllLibraryEntries?.Count}");
        Console.WriteLine($"Checked state entries: {checkedState.Count}");
        Console.WriteLine($"Checked entries: {string.Join(", ", checkedState.Where(x => x.Value).Select(x => x.Key))}");
        Console.WriteLine($"Unchecked entries: {string.Join(", ", checkedState.Where(x => !x.Value).Select(x => x.Key))}");
        
        if (SessionEntries == null || AllLibraryEntries == null) 
        {
            Console.WriteLine("ERROR: SessionEntries or AllLibraryEntries is null!");
            return;
        }

        // Iterate over ALL checked items in the modal, not just existing SessionEntries
        foreach (var checkedItem in checkedState)
        {
            int entryId = checkedItem.Key;
            bool isChecked = checkedItem.Value;
            
            // Find the SessionEntry for this library item
            var sessionEntry = SessionEntries.FirstOrDefault(e => e.EntryId == entryId);
            
            if (sessionEntry != null)
            {
                // Update existing SessionEntry
                sessionEntry.ExtraRepeatCount = isChecked ? 1 : 0;
                Console.WriteLine($"  Updating existing EntryId {entryId}: ExtraRepeatCount = {sessionEntry.ExtraRepeatCount}");
                await OnExtraRepeatChanged.InvokeAsync((sessionEntry, isChecked));
            }
            else if (isChecked)
            {
                // Create new SessionEntry for library items not in session yet
                var libraryEntry = AllLibraryEntries.FirstOrDefault(e => e.Id == entryId);
                if (libraryEntry != null)
                {
                    var newSessionEntry = new SessionEntry
                    {
                        EntryId = entryId,
                        ExtraRepeatCount = 1,
                        Status = SessionStatus.NotStarted,
                        RepetitionCount = 0,
                        RepeatedToday = false,
                        StudyEntry = libraryEntry
                    };
                    Console.WriteLine($"  Creating new EntryId {entryId}: ExtraRepeatCount = 1");
                    await OnExtraRepeatChanged.InvokeAsync((newSessionEntry, true));
                }
            }
            else
            {
                // Item is unchecked but doesn't exist in session - no action needed
                Console.WriteLine($"  EntryId {entryId} unchecked (not in session)");
            }
        }
        
        Console.WriteLine($"Invoking OnSaveCompleted callback");
        await OnSaveCompleted.InvokeAsync();
        Console.WriteLine($"========== SAVE COMPLETED ==========");
    }

    private void OnCheckboxChange(int entryId, bool isChecked)
    {
        checkedState[entryId] = isChecked;
        Console.WriteLine($"[CHECKBOX] EntryId {entryId} toggled: {isChecked}");
    }

    private async Task OnBackdropClick()
    {
        await OnClose.InvokeAsync();
    }

    private async Task OnCloseClick()
    {
        Console.WriteLine($"[MODAL] Close button clicked");
        await OnClose.InvokeAsync();
    }

    private string TruncateHtml(string html, int maxLength)
    {
        if (string.IsNullOrEmpty(html))
            return "";

        var text = System.Text.RegularExpressions.Regex.Replace(html, "<[^>]+>", "");

        if (text.Length <= maxLength)
            return text;

        return text.Substring(0, maxLength) + "...";
    }
}