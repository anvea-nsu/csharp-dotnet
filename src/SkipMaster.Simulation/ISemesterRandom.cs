using SkipMaster.ContestApi;

namespace SkipMaster.Simulation;

public interface ISemesterRandom
{
    IRandomSource CreateForRules();

    IRandomSource CreateForLesson(int day, Subject subject);
}
