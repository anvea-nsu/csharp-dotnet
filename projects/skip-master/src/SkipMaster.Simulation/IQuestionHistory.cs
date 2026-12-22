using SkipMaster.ContestApi;

namespace SkipMaster.Simulation;

public interface IQuestionHistory
{
    Task<bool[]> GetAskedOnDayAsync(int day);

    Task RecordAsync(int day, Subject subject, bool asked);
}
