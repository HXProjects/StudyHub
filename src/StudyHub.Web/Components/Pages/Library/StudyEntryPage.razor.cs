using StudyHub.Services;
using Microsoft.AspNetCore.Components;
using StudyHub.Domain.Repetition;

namespace StudyHub.Web.Components.Pages.Library
{
    public partial class StudyEntryPage
    {
        [Inject]
        private LibraryService libraryService { get; set; } = null!;

        private StudyEntry? currentEntry;
        private bool isEditMode = false;
        private bool isSavingData = false;
        private string? errorMsg;
        private string estimatedDuration = "00:00:00";
        private string actualDuration = "00:00:00";

        [Parameter]
        public int Id { get; set; }

        protected override async Task OnInitializedAsync()
        {
            currentEntry = await libraryService.GetEntry(Id);
            currentEntry ??= new StudyEntry();
            
            // Initialize time strings from the entry
            if (currentEntry != null)
            {
                estimatedDuration = currentEntry.Estimated.ToString(@"hh\:mm\:ss");
                actualDuration = currentEntry.Actual.ToString(@"hh\:mm\:ss");
            }
        }

        private void StartEdit()
        {
            isEditMode = true;
            errorMsg = null;
        }

        private void CancelEdit()
        {
            isEditMode = false;
            errorMsg = null;
            // Reload the entry to discard changes
            _ = OnInitializedAsync();
        }

        private async Task HandleUpdate()
        {
            try
            {
                isSavingData = true;
                errorMsg = null;

                if (currentEntry == null)
                    throw new InvalidOperationException("Entry not found");

                // Validate required fields
                if (string.IsNullOrWhiteSpace(currentEntry.Category))
                    throw new InvalidOperationException("Category is required");
                if (string.IsNullOrWhiteSpace(currentEntry.Topic))
                    throw new InvalidOperationException("Topic is required");
                if (string.IsNullOrWhiteSpace(currentEntry.Unit))
                    throw new InvalidOperationException("Unit is required");
                if (string.IsNullOrWhiteSpace(currentEntry.Content))
                    throw new InvalidOperationException("Content is required");

                // Parse time durations
                if (!TimeSpan.TryParse(estimatedDuration, out var estimated))
                    throw new InvalidOperationException("Invalid estimated time format. Use HH:mm:ss");
                if (!TimeSpan.TryParse(actualDuration, out var actual))
                    throw new InvalidOperationException("Invalid actual time format. Use HH:mm:ss");

                currentEntry.Estimated = estimated;
                currentEntry.Actual = actual;

                // Update the entry
                await libraryService.UpdateEntry(currentEntry);
                isEditMode = false;
            }
            catch (Exception ex)
            {
                errorMsg = ex.Message;
            }
            finally
            {
                isSavingData = false;
            }
        }
    }
}