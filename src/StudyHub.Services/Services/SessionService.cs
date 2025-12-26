using StudyHub.Services;
using StudyHub.Domain.Repetition;

namespace StudyHub.Services
{
    public class SessionService
    {
        private readonly FileRepository _fileRepository;
        private readonly LibraryService _libraryService;
        private readonly string _filePath;

        public SessionService(LibraryService libraryService, FileRepository fileRepository, string filePath)
        {
            _libraryService = libraryService;
            _fileRepository = fileRepository;
            _filePath = filePath;
        }

        /// <summary>
        /// Resets RepeatedToday flag for entries not studied today
        /// Called on app startup to reset daily repetition flags
        /// </summary>
        public void ResetDailyRepeatFlags()
        {
            if (!File.Exists(_filePath))
            {
                return;
            }

            var sessions = _fileRepository.LoadEntries<SessionEntry>(_filePath);
            var today = DateTime.Today;

            foreach (var entry in sessions)
            {
                // If last studied date is not today, reset the RepeatedToday flag
                if (entry.LastStudiedDate != today)
                {
                    entry.RepeatedToday = false;
                }
            }

            _fileRepository.SaveEntries(sessions, _filePath);
        }

        /// <summary>
        /// Gets all entries that are due for study today
        /// </summary>
        public async Task<IEnumerable<SessionEntry>> GetEntriesForToday()
        {
            if (!File.Exists(_filePath))
            {
                return new List<SessionEntry>();
            }

            var sessions = _fileRepository.LoadEntries<SessionEntry>(_filePath);
            var allEntries = await _libraryService.GetEntries();
            var today = DateTime.Today;
            var sessionsResult = sessions.Where(entry => IsForToday(entry)).ToList();
            
            sessionsResult.ForEach(entry =>
            {
                var libraryEntry = allEntries.FirstOrDefault(e => e.Id == entry.EntryId);
                if (libraryEntry != null)
                {
                    // Populate missing values from library entry
                    entry.Category = libraryEntry.Category;
                    entry.Topic = libraryEntry.Topic;
                    entry.Unit = libraryEntry.Unit;
                    entry.StartDate = libraryEntry.StartDate;
                    entry.Estimated = libraryEntry.Estimated;
                    entry.Actual = libraryEntry.Actual;
                    entry.Content = libraryEntry.Content;
                }
            });

            return sessionsResult.ToList();
        }

        /// <summary>
        /// Checks if entry should be studied today based on spaced repetition
        /// </summary>
        public bool IsForToday(SessionEntry entry)
        {
            var today = DateTime.Today;

            if (entry.LastStudiedDate.Equals(DateTime.MinValue))
            {
                return entry.StartDate <= today;
            }

            var daysSinceLastStudy = (today - entry.LastStudiedDate).TotalDays;
            var interval = Math.Pow(2, entry.RepetitionCount);

            return daysSinceLastStudy >= interval;
        }

        /// <summary>
        /// Gets total estimated time for today's session
        /// </summary>
        public TimeSpan GetTotalEstimatedTime(IEnumerable<SessionEntry> entries)
        {
            return entries.Aggregate(TimeSpan.Zero, (total, entry) => total.Add(entry.Estimated));
        }

        /// <summary>
        /// Gets remaining estimated time based on completed entries
        /// </summary>
        public TimeSpan GetRemainingEstimatedTime(IEnumerable<SessionEntry> entries)
        {
            var remaining = entries
                .Where(e => e.Status != SessionStatus.Completed && e.Status != SessionStatus.ReviewAgain)
                .Aggregate(TimeSpan.Zero, (total, entry) => total.Add(entry.Estimated));

            return remaining;
        }

        /// <summary>
        /// Gets count of completed entries
        /// </summary>
        public int GetCompletedCount(IEnumerable<SessionEntry> entries)
        {
            return entries.Count(e => e.Status == SessionStatus.Completed);
        }

        /// <summary>
        /// Marks an entry as completed with adjusted study time
        /// </summary>
        public void MarkAsCompleted(SessionEntry entry, TimeSpan adjustedTime)
        {
            entry.Status = SessionStatus.Completed;
            entry.RepeatedToday = true;
            entry.LastStudiedDate = DateTime.Today;
            entry.RepetitionCount += 1;
            entry.NextStudyDate = CalculateNextStudyDate(entry);
            entry.TimeSpentToday = adjustedTime;
        }

        /// <summary>
        /// Marks an entry for review again today
        /// </summary>
        public void MarkForReview(SessionEntry entry)
        {
            entry.Status = SessionStatus.ReviewAgain;
        }

        /// <summary>
        /// Calculates next study date using simple spaced repetition (exponential backoff)
        /// </summary>
        private DateTime CalculateNextStudyDate(SessionEntry entry)
        {
            var dayMultiplier = Math.Pow(2, entry.RepetitionCount);
            return DateTime.Today.AddDays(dayMultiplier);
        }

        /// <summary>
        /// Updates the estimated time for an entry in the library
        /// </summary>
        public async Task UpdateEstimatedTime(int entryId, TimeSpan estimatedTime)
        {
            var entries = await _libraryService.GetEntries();
            var entry = entries.FirstOrDefault(e => e.Id == entryId);

            if (entry != null)
            {
                entry.Estimated = estimatedTime;
                entry.Actual = estimatedTime;
                await _libraryService.UpdateEntry(entry);
            }
        }

        /// <summary>
        /// Updates session entry
        /// </summary>
        public async Task UpdateEntry(SessionEntry updatedEntry)
        {
            var sessions = _fileRepository.LoadEntries<SessionEntry>(_filePath);

            var existingEntry = sessions.FirstOrDefault(e => e.Id == updatedEntry.Id);

            if (existingEntry != null)
            {
                existingEntry.RepeatedToday = updatedEntry.RepeatedToday;
                existingEntry.RepetitionCount = updatedEntry.RepetitionCount;
                existingEntry.LastStudiedDate = updatedEntry.LastStudiedDate;
                existingEntry.NextStudyDate = updatedEntry.NextStudyDate;
                existingEntry.Status = updatedEntry.Status;
                existingEntry.TimeSpentToday = updatedEntry.TimeSpentToday;
            }

            _fileRepository.SaveEntries(sessions, _filePath);

            // Also update the main library entry
            // Create a StudyEntry object from the SessionEntry data
            var libraryEntry = new StudyEntry
            {
                Id = updatedEntry.Id,
                Category = updatedEntry.Category,
                Topic = updatedEntry.Topic,
                Unit = updatedEntry.Unit,
                StartDate = updatedEntry.StartDate,
                Estimated = updatedEntry.Estimated,
                Actual = updatedEntry.TimeSpentToday,
                Content = updatedEntry.Content
            };
            
            await _libraryService.UpdateEntry(libraryEntry);
        }
    }
}
