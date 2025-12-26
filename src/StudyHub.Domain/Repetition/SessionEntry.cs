using StudyHub.Domain.Repetition;

public class SessionEntry : StudyEntry
{
    public int SessionId { get; set; }
    public int EntryId { get; set; }
    public bool RepeatedToday { get; set; }
    public int RepetitionCount { get; set; }
    public DateTime LastStudiedDate { get; set; }
    public DateTime NextStudyDate { get; set; }
    public StudyEntry StudyEntry {get; set; } = new StudyEntry();
        // New properties for session tracking
    public SessionStatus Status { get; set; } = SessionStatus.NotStarted;
    public TimeSpan TimeSpentToday { get; set; } = TimeSpan.Zero;
    public DateTime? StudyStartedTime { get; set; }
}