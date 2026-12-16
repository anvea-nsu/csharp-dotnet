using SkipMaster.ContestApi;

namespace SkipMaster.Simulation;

public static class Subjects
{
    public const int Count = 6;

    public static readonly Subject[] All =
    {
        Subject.Calculus,
        Subject.LinearAlgebra,
        Subject.DiscreteMath,
        Subject.Programming,
        Subject.Physics,
        Subject.English,
    };

    public static string GetName(Subject subject)
    {
        switch (subject)
        {
            case Subject.Calculus:
                return "Матанализ";
            case Subject.LinearAlgebra:
                return "Линейная алгебра";
            case Subject.DiscreteMath:
                return "Дискретная математика";
            case Subject.Programming:
                return "Программирование";
            case Subject.Physics:
                return "Физика";
            case Subject.English:
                return "Английский язык";
            default:
                throw new ArgumentOutOfRangeException(nameof(subject), subject, "Неизвестный предмет.");
        }
    }

    public static string FormatList(bool[] flags)
    {
        List<string> names = new List<string>();
        for (int i = 0; i < Count; i++)
        {
            if (flags[i])
            {
                names.Add(GetName((Subject)i));
            }
        }

        if (names.Count == 0)
        {
            return "—";
        }

        return string.Join(", ", names);
    }
}
