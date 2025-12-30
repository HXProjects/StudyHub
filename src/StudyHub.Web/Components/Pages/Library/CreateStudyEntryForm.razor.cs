using StudyHub.Services;
using Microsoft.AspNetCore.Components;
using StudyHub.Domain.Repetition;

namespace StudyHub.Web.Components.Pages.Library
{
    public partial class CreateStudyEntryForm
    {
        [Inject]
        private LibraryService? libraryService { get; set; }

        [Inject]
        private SessionService? sessionService { get; set; }

// explain why we use Parameter attribute
// The Parameter attribute is used to define properties that can receive values from a parent component.
// so in this case we use it to allow the parent component to handle events when a new entry is created or when the form is cancelled.
// describe what happens when OnEntryCreated is invoked
// When OnEntryCreated is invoked, it triggers any event handlers that have been attached to this event callback, allowing the parent component to respond to the creation of a new study entry, such as updating a list or closing the form.   
// when new entry is created i need to add session entry to the study session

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
                Content = "",
                Estimated = TimeSpan.FromMinutes(3),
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
                    
                    // Add session entry for tracking
                    if (sessionService != null)
                    {
                        await sessionService.AddSessionEntryForNewStudyEntry(newEntry);
                    }
                    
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