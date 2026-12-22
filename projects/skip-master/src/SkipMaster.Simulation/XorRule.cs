using SkipMaster.ContestApi;

namespace SkipMaster.Simulation;

public class XorRule : TeacherRule
{
    public XorRule(Subject subjectA, Subject subjectB)
    {
        if (subjectA == subjectB)
        {
            throw new ArgumentException("Предметы A и Б не могут совпадать.");
        }

        SubjectA = subjectA;
        SubjectB = subjectB;
    }

    public Subject SubjectA { get; }

    public Subject SubjectB { get; }

    public override bool ShouldAsk(bool[] askedYesterday, IRandomSource random)
    {
        return askedYesterday[(int)SubjectA] != askedYesterday[(int)SubjectB];
    }

    public override string Describe()
    {
        return $"спрашивает, если вчера спрашивали ровно по одному из предметов «{Subjects.GetName(SubjectA)}» и «{Subjects.GetName(SubjectB)}»";
    }
}
