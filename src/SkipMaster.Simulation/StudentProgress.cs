namespace SkipMaster.Simulation;

public class StudentProgress
{
    public int DaysCompleted { get; private set; }

    public int SkippedClasses { get; private set; }

    public int PiesEaten { get; private set; }

    public bool Expelled { get; private set; }

    public int Pleasure
    {
        get
        {
            if (Expelled)
            {
                return 0;
            }

            return SkippedClasses + PiesEaten;
        }
    }

    public int PleasureBeforeExpulsion
    {
        get { return SkippedClasses + PiesEaten; }
    }

    public double AveragePleasurePerDay
    {
        get
        {
            if (DaysCompleted == 0)
            {
                return 0;
            }

            return (double)Pleasure / DaysCompleted;
        }
    }

    public void AddDay(bool[] attended, bool[] asked)
    {
        DaysCompleted++;
        PiesEaten++;

        for (int i = 0; i < Subjects.Count; i++)
        {
            if (!attended[i])
            {
                SkippedClasses++;
                if (asked[i])
                {
                    Expelled = true;
                }
            }
        }
    }
}
