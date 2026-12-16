using SkipMaster.ContestApi;
using SkipMaster.Simulation;

namespace SkipMaster.Persistence;

internal class RuleRow
{
    public Guid SemesterId { get; set; }
    public Subject Subject { get; set; }
    public string Kind { get; set; }
    public Subject? SubjectA { get; set; }
    public Subject? SubjectB { get; set; }

    public void SetRule(TeacherRule rule)
    {
        if (rule is RandomRule)
        {
            Kind = "random";
        }
        else if (rule is CopyRule copy)
        {
            Kind = "copy";
            SubjectA = copy.SubjectA;
        }
        else if (rule is XorRule xor)
        {
            Kind = "xor";
            SubjectA = xor.SubjectA;
            SubjectB = xor.SubjectB;
        }
        else
        {
            throw new ArgumentException("Неизвестное правило преподавателя.");
        }
    }

    public TeacherRule ToRule()
    {
        switch (Kind)
        {
            case "random":
                return new RandomRule();
            case "copy":
                return new CopyRule(SubjectA.Value);
            case "xor":
                return new XorRule(SubjectA.Value, SubjectB.Value);
            default:
                throw new InvalidDataException("Неизвестный тип сохранённого правила.");
        }
    }
}
