using StudyHub.Domain.Repetition;

public class SessionEntry
{
    public int Id { get; set; }
    public int EntryId { get; set; }
    
    // Session-specific tracking properties
    public bool RepeatedToday { get; set; }
    public int RepetitionCount { get; set; }
    public DateOnly LastStudiedDate { get; set; }
    public SessionStatus Status { get; set; } = SessionStatus.NotStarted;
    public TimeSpan TimeSpentToday { get; set; } = TimeSpan.Zero;
    public DateTime? StudyStartedTime { get; set; }
    public int ExtraRepeatCount { get; set; } = 0;
    
    // Reference to the study entry
    public StudyEntry? StudyEntry { get; set; }
}