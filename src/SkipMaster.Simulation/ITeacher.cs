using SkipMaster.ContestApi;

namespace SkipMaster.Simulation;

public interface ITeacher
{
    Subject Subject { get; }

    Task<bool> HoldLessonAsync(int day, bool studentAttends);
}
