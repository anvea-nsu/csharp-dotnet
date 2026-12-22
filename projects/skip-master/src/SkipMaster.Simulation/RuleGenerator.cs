using SkipMaster.ContestApi;

namespace SkipMaster.Simulation;

public static class RuleGenerator
{
    public static TeacherRule[] Generate(IRandomSource random)
    {
        TeacherRule[] rules = new TeacherRule[Subjects.Count];
        for (int i = 0; i < Subjects.Count; i++)
        {
            rules[i] = GenerateOne(random);
        }

        return rules;
    }

    private static TeacherRule GenerateOne(IRandomSource random)
    {
        int ruleNumber = random.Next(3);
        if (ruleNumber == 0)
        {
            return new RandomRule();
        }

        Subject subjectA = (Subject)random.Next(Subjects.Count);
        if (ruleNumber == 1)
        {
            return new CopyRule(subjectA);
        }

        Subject subjectB = (Subject)random.Next(Subjects.Count - 1);
        if (subjectB >= subjectA)
        {
            subjectB++;
        }

        return new XorRule(subjectA, subjectB);
    }
}
