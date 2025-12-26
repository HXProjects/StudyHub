using StudyHub.Services;
using StudyHub.Domain.Repetition;
using Microsoft.AspNetCore.Components;

namespace StudyHub.Web.Components.Pages.Library
{
    public partial class Library
    {
        [Inject]
        private LibraryService libraryService { get; set; } = null!;

        [Inject]
        private NavigationManager NavigationManager { get; set; } = null!;

        private IEnumerable<StudyEntry> entries = [];
        private bool showCreateForm = false;

        protected override async Task OnInitializedAsync()
        {
            await LoadEntries();
        }

        private async Task LoadEntries()
        {
            entries = await libraryService.GetEntries();
        }

        private void OpenCreateForm()
        {
            showCreateForm = true;
        }

        private void CloseCreateForm()
        {
            showCreateForm = false;
        }

        private async Task OnEntryCreated()
        {
            await LoadEntries();
            showCreateForm = false;
        }
        private void NavigateToEntry(int id)
        {
            // Navigate to the study entry page
            var url = $"/studyentrypage/{id}";
            NavigationManager.NavigateTo(url);
        }
    }
}
