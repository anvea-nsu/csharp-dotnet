using SkipMaster.ContestApi;

namespace SkipMaster.Strategies;

public class InferenceStrategy : ISkipStrategy
{
    private const int SubjectCount = 6;
    private const int FirstDay = 1;
    private const int SemesterDays = 100;
    private const double RandomAskProbability = 0.5;

    private const double RuleProbability = 1.0 / 3;
    private const int PairCount = SubjectCount * (SubjectCount - 1) / 2;

    private const int HypothesisCount = 1 + SubjectCount + PairCount;
    private const int RandomHypothesis = 0;
    private static readonly int[] HypothesisA = new int[HypothesisCount];
    private static readonly int[] HypothesisB = new int[HypothesisCount];
    private static readonly double[] Prior = new double[HypothesisCount];

    static InferenceStrategy()
    {
        HypothesisA[RandomHypothesis] = -1;
        HypothesisB[RandomHypothesis] = -1;
        Prior[RandomHypothesis] = RuleProbability;

        int h = RandomHypothesis + 1;
        for (int a = 0; a < SubjectCount; a++)
        {
            HypothesisA[h] = a;
            HypothesisB[h] = -1;
            Prior[h] = RuleProbability / SubjectCount;
            h++;
        }

        for (int a = 0; a < SubjectCount; a++)
        {
            for (int b = a + 1; b < SubjectCount; b++)
            {
                HypothesisA[h] = a;
                HypothesisB[h] = b;
                Prior[h] = RuleProbability / PairCount;
                h++;
            }
        }
    }

    public string Name
    {
        get { return "Inference"; }
    }

    public bool[] DecideDay(int day, IReadOnlyStudentHistory history)
    {
        double[,] weights = new double[SubjectCount, HypothesisCount];
        for (int s = 0; s < SubjectCount; s++)
        {
            for (int h = 0; h < HypothesisCount; h++)
            {
                weights[s, h] = Prior[h];
            }
        }

        bool[] askedYesterday = new bool[SubjectCount];
        int pleasure = 0;
        int observedDays = 0;
        int[] askCount = new int[SubjectCount];

        for (int d = FirstDay; d < day; d++)
        {
            bool[] askedThatDay = new bool[SubjectCount];
            for (int s = 0; s < SubjectCount; s++)
            {
                Subject subject = (Subject)s;
                if (!history.Attended(d, subject))
                {
                    pleasure++;
                }
                else
                {
                    bool? wasAsked = history.WasAsked(d, subject);
                    askedThatDay[s] = wasAsked.HasValue && wasAsked.Value;
                }
            }

            pleasure++;

            for (int s = 0; s < SubjectCount; s++)
            {
                if (askedThatDay[s])
                {
                    askCount[s]++;
                }

                weights[s, RandomHypothesis] *= RandomAskProbability;
                for (int h = RandomHypothesis + 1; h < HypothesisCount; h++)
                {
                    if (Predicts(h, askedYesterday) != askedThatDay[s])
                    {
                        weights[s, h] = 0;
                    }
                }
            }

            askedYesterday = askedThatDay;
            observedDays++;
        }

        double[] askProbability = new double[SubjectCount];
        double[] randomRuleProbability = new double[SubjectCount];
        for (int s = 0; s < SubjectCount; s++)
        {
            double total = 0;
            double askWeight = weights[s, RandomHypothesis] * RandomAskProbability;
            for (int h = 0; h < HypothesisCount; h++)
            {
                total += weights[s, h];
                if (h != RandomHypothesis && Predicts(h, askedYesterday))
                {
                    askWeight += weights[s, h];
                }
            }

            if (total <= 0)
            {
                askProbability[s] = 1;
                randomRuleProbability[s] = 1;
                continue;
            }

            askProbability[s] = askWeight / total;
            randomRuleProbability[s] = weights[s, RandomHypothesis] / total;
        }

        int remainingDays = Math.Max(0, SemesterDays - day);
        double dailyGain = 1;
        for (int s = 0; s < SubjectCount; s++)
        {
            double askRate;
            if (observedDays == 0)
            {
                askRate = RandomAskProbability;
            }
            else
            {
                askRate = (double)askCount[s] / observedDays;
            }

            dailyGain += (1 - randomRuleProbability[s]) * (1 - askRate);
        }

        double stake = pleasure + 1 + remainingDays * dailyGain;

        int[] order = new int[SubjectCount];
        for (int s = 0; s < SubjectCount; s++)
        {
            order[s] = s;
        }

        for (int i = 1; i < SubjectCount; i++)
        {
            int current = order[i];
            int j = i - 1;
            while (j >= 0 && IsSafer(current, order[j], askProbability))
            {
                order[j + 1] = order[j];
                j--;
            }

            order[j + 1] = current;
        }

        bool[] decisions = new bool[SubjectCount];
        for (int s = 0; s < SubjectCount; s++)
        {
            decisions[s] = true;
        }

        for (int i = 0; i < SubjectCount; i++)
        {
            int s = order[i];
            if (askProbability[s] * (stake + 1) >= 1)
            {
                break;
            }

            decisions[s] = false;
            stake += 1;
        }

        return decisions;
    }

    private static bool Predicts(int h, bool[] askedYesterday)
    {
        bool askedA = askedYesterday[HypothesisA[h]];
        if (HypothesisB[h] < 0)
        {
            return askedA;
        }

        bool askedB = askedYesterday[HypothesisB[h]];
        return askedA != askedB;
    }

    private static bool IsSafer(int x, int y, double[] askProbability)
    {
        if (askProbability[x] != askProbability[y])
        {
            return askProbability[x] < askProbability[y];
        }

        return x < y;
    }
}
