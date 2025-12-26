using StudyHub.Domain.Repetition;
using System.Text.Json;

namespace StudyHub.Services
{
    public class LibraryService
    {
        private readonly string _filePath;
        private readonly FileRepository _fileRepository;
        public LibraryService(FileRepository fileRepository, string filePath)
        {
            _fileRepository = fileRepository;
            _filePath = filePath;
        }

        public async Task<IEnumerable<StudyEntry>> GetEntries()
        {
            if (!File.Exists(_filePath))
            {
                return new List<StudyEntry>(); 
            }
            string jsonString = await File.ReadAllTextAsync(_filePath);

            return JsonSerializer.Deserialize<List<StudyEntry>>(jsonString) ?? new List<StudyEntry>();
        }

        public async Task<StudyEntry> GetEntry(int id)
        {
            if (!File.Exists(_filePath))
            {
                return new StudyEntry(); 
            }
            string jsonString = await File.ReadAllTextAsync(_filePath);

            var entries = JsonSerializer.Deserialize<List<StudyEntry>>(jsonString) ?? new List<StudyEntry>();
            return entries.FirstOrDefault(e => e.Id == id) ?? new StudyEntry();
        }
        public async Task UpdateEntry(StudyEntry updatedEntry)
        {
            var entries = (await GetEntries()).ToList();

            var existingEntry = entries.FirstOrDefault(e => e.Id == updatedEntry.Id);

            if (existingEntry != null)
            {
                existingEntry.Category = updatedEntry.Category;
                existingEntry.Topic = updatedEntry.Topic;
                existingEntry.Unit = updatedEntry.Unit;
                existingEntry.StartDate = updatedEntry.StartDate;
                existingEntry.Estimated = updatedEntry.Estimated;
                existingEntry.Actual = updatedEntry.Actual;
                existingEntry.Content = updatedEntry.Content;
            }

            _fileRepository.SaveEntries(entries, _filePath);
        }

        public async Task AddEntry( StudyEntry newEntry)
        {
            var entries = (await GetEntries()).ToList();

            int newId =  entries.Max(e => e.Id) + 1;
            newEntry.Id = newId;

            entries.Add(newEntry);

            _fileRepository.SaveEntries(entries, _filePath);

        }
    }
}
