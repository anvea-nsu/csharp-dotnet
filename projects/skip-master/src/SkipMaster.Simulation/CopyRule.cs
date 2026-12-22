using SkipMaster.ContestApi;

namespace SkipMaster.Simulation;

public class CopyRule : TeacherRule
{
    public CopyRule(Subject subjectA)
    {
        SubjectA = subjectA;
    }

    public Subject SubjectA { get; }

    public override bool ShouldAsk(bool[] askedYesterday, IRandomSource random)
    {
        return askedYesterday[(int)SubjectA];
    }

    public override string Describe()
    {
        return $"спрашивает, если вчера спрашивали по предмету «{Subjects.GetName(SubjectA)}»";
    }
}
