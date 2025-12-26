using StudyHub.Services;
using Microsoft.AspNetCore.Components;
using StudyHub.Domain.Repetition;

namespace StudyHub.Web.Components.Pages.Library
{
    public partial class CreateStudyEntryForm
    {
        [Inject]
        private LibraryService? libraryService { get; set; }

        [Parameter]
        public EventCallback OnEntryCreated { get; set; }

        [Parameter]
        public EventCallback OnCancel { get; set; }

        private StudyEntry newEntry = new();
        private string estimatedTime = "00:00:00";
        private string actualTime = "00:00:00";
        private string? errorMessage;
        private bool isSubmitting = false;

        protected override void OnInitialized()
        {
            newEntry = new StudyEntry 
            { 
                StartDate = DateTime.Today,
                Category = "",
                Topic = "",
                Unit = "",
                Content = ""
            };
        }

        private async Task HandleSubmit()
        {
            try
            {
                isSubmitting = true;
                errorMessage = null;

                // Validate required fields              
                if (string.IsNullOrWhiteSpace(newEntry.Category))
                    throw new InvalidOperationException("Category is required");
                if (string.IsNullOrWhiteSpace(newEntry.Topic))
                    throw new InvalidOperationException("Topic is required");
                if (string.IsNullOrWhiteSpace(newEntry.Unit))
                    throw new InvalidOperationException("Unit is required");
                if (string.IsNullOrWhiteSpace(newEntry.Content))
                    throw new InvalidOperationException("Content is required");

                // Parse time durations
                if (!TimeSpan.TryParse(estimatedTime, out var estimated))
                    throw new InvalidOperationException("Invalid estimated time format. Use HH:mm:ss");
                if (!TimeSpan.TryParse(actualTime, out var actual))
                    throw new InvalidOperationException("Invalid actual time format. Use HH:mm:ss");

                newEntry.Estimated = estimated;
                newEntry.Actual = actual;

                // Save to library
                if (libraryService != null)
                {
                    await libraryService.AddEntry(newEntry);
                    await OnEntryCreated.InvokeAsync();
                }
            }
            catch (Exception ex)
            {
                errorMessage = ex.Message;
            }
            finally
            {
                isSubmitting = false;
            }
        }
        
    }
}