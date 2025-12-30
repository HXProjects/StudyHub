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
        /// Resets RepeatedToday flag and status for entries not studied today
        /// Called on app startup to reset daily repetition flags
        /// </summary>
        public async Task ResetDailyRepeatFlags()
        {
            if (!File.Exists(_filePath))
            {
                return;
            }

            var sessions = await _fileRepository.LoadEntries<SessionEntry>(_filePath);
            var today = DateOnly.FromDateTime(DateTime.Today);

            foreach (var entry in sessions)
            {
                if (entry.LastStudiedDate != today)
                {
                    entry.RepeatedToday = false;
                    entry.Status = SessionStatus.NotStarted;
                }
            }

            await _fileRepository.SaveEntries(sessions, _filePath);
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

            var sessions = await _fileRepository.LoadEntries<SessionEntry>(_filePath);
            var allEntries = await _libraryService.GetEntries();
            var today = DateTime.Today;
            var sessionsResult = sessions.Where(entry => IsForToday(entry, allEntries)).ToList();
            
            sessionsResult.ForEach(entry =>
            {
                var libraryEntry = allEntries.FirstOrDefault(e => e.Id == entry.EntryId);
                if (libraryEntry != null)
                {
                    entry.StudyEntry = libraryEntry;
                }
            });

            return sessionsResult.ToList();
        }

        /// <summary>
        /// Gets all session entries without spaced repetition filtering
        /// </summary>
        public async Task<IEnumerable<SessionEntry>> GetAllSessionEntries()
        {
            if (!File.Exists(_filePath))
            {
                return new List<SessionEntry>();
            }

            var sessions = await _fileRepository.LoadEntries<SessionEntry>(_filePath);
            var allEntries = await _libraryService.GetEntries();

            sessions.ForEach(entry =>
            {
                var libraryEntry = allEntries.FirstOrDefault(e => e.Id == entry.EntryId);
                if (libraryEntry != null)
                {
                    entry.StudyEntry = libraryEntry;
                }
            });

            return sessions;
        }

        /// <summary>
        /// Checks if entry should be studied today based on spaced repetition
        /// Uses days elapsed since StartDate and exponential backoff: 2^RepetitionCount
        /// RepetitionCount=0 (new material) shows on day 0 (the day it was created)
        /// </summary>
        public bool IsForToday(SessionEntry entry, IEnumerable<StudyEntry> allEntries)
        {
            var today = DateTime.Today;

            if (entry.ExtraRepeatCount > 0 && !entry.RepeatedToday)
            {
                return true;
            }

            var studyEntry = allEntries.FirstOrDefault(e => e.Id == entry.EntryId);
            if (studyEntry == null)
            {
                return false;
            }

            if (entry.RepeatedToday)
            {
                return false;
            }

            var daysSinceStart = (today.Date - studyEntry.StartDate.Date).Days;

            if (daysSinceStart < 0)
            {
                return false;
            }

            var requiredInterval = Math.Pow(2, entry.RepetitionCount);

            return daysSinceStart >= requiredInterval;
        }

        /// <summary>
        /// Gets total estimated time for today's session
        /// </summary>
        public TimeSpan GetTotalEstimatedTime(IEnumerable<SessionEntry> entries)
        {
            return entries.Aggregate(TimeSpan.Zero, (total, entry) => 
                total.Add(entry.StudyEntry?.Estimated ?? TimeSpan.Zero));
        }

        /// <summary>
        /// Gets remaining estimated time based on completed entries
        /// </summary>
        public TimeSpan GetRemainingEstimatedTime(IEnumerable<SessionEntry> entries)
        {
            var remaining = entries
                .Where(e => e.Status != SessionStatus.Completed && e.Status != SessionStatus.ReviewAgain)
                .Aggregate(TimeSpan.Zero, (total, entry) => 
                    total.Add(entry.StudyEntry?.Estimated ?? TimeSpan.Zero));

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
            entry.LastStudiedDate = DateOnly.FromDateTime(DateTime.Today);
            entry.RepetitionCount += 1;
            entry.TimeSpentToday = adjustedTime;
            entry.ExtraRepeatCount = 0;
        }

        /// <summary>
        /// Marks an entry for review again today
        /// </summary>
        public void MarkForReview(SessionEntry entry)
        {
            entry.Status = SessionStatus.ReviewAgain;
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
        /// Calculates the next session entry ID
        /// </summary>
        private async Task<int> GetNextSessionId()
        {
            var sessions = await _fileRepository.LoadEntries<SessionEntry>(_filePath);
            return sessions.Count > 0 ? sessions.Max(e => e.Id) + 1 : 1;
        }

        /// <summary>
        /// Creates and adds a session entry for a newly created study entry
        /// Note: StudyEntry is NOT stored in session JSON - it's populated from library on demand
        /// The library (library.json) is the single source of truth for study content
        /// </summary>
        public async Task AddSessionEntryForNewStudyEntry(StudyEntry studyEntry)
        {
            var sessionEntry = new SessionEntry
            {
                Id = await GetNextSessionId(),
                EntryId = studyEntry.Id,
                StudyEntry = null,
                RepeatedToday = false,
                RepetitionCount = 0,
                LastStudiedDate = default,
                Status = SessionStatus.NotStarted,
                TimeSpentToday = TimeSpan.Zero,
                ExtraRepeatCount = 0
            };

            var sessions = await _fileRepository.LoadEntries<SessionEntry>(_filePath);
            sessions.Add(sessionEntry);
            await _fileRepository.SaveEntries(sessions, _filePath);
        }

        /// <summary>
        /// Updates session entry
        /// </summary>
        public async Task UpdateEntry(SessionEntry updatedEntry)
        {
            var sessions = await _fileRepository.LoadEntries<SessionEntry>(_filePath);

            var existingEntry = sessions.FirstOrDefault(e => e.EntryId == updatedEntry.EntryId);

            if (existingEntry != null)
            {
                existingEntry.RepeatedToday = updatedEntry.RepeatedToday;
                existingEntry.RepetitionCount = updatedEntry.RepetitionCount;
                existingEntry.LastStudiedDate = updatedEntry.LastStudiedDate;
                existingEntry.Status = updatedEntry.Status;
                existingEntry.TimeSpentToday = updatedEntry.TimeSpentToday;
                existingEntry.ExtraRepeatCount = updatedEntry.ExtraRepeatCount;
            }

            await _fileRepository.SaveEntries(sessions, _filePath);

            if (updatedEntry.Status == SessionStatus.Completed || updatedEntry.TimeSpentToday > TimeSpan.Zero)
            {
                if (updatedEntry.StudyEntry != null)
                {
                    updatedEntry.StudyEntry.Actual = updatedEntry.TimeSpentToday;
                    await _libraryService.UpdateEntry(updatedEntry.StudyEntry);
                }
            }
        }
    }
}
