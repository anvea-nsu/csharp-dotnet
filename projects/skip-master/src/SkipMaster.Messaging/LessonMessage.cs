namespace SkipMaster.Messaging;

public class LessonMessage
{
    public required Guid SemesterId { get; init; }
    public required int Day { get; init; }
    public required int Subject { get; init; }
    public required bool Asked { get; init; }
}
