using System;
using System.Linq;

namespace IFLife
{
    public static class LifeGoals
    {
        readonly struct Requirement
        {
            public readonly string Label;
            public readonly int Minimum;
            public readonly Func<Player, int> Score;

            public Requirement(string label, int minimum, Func<Player, int> score)
            {
                Label = label;
                Minimum = minimum;
                Score = score;
            }
        }

        static readonly Requirement[][] AllRequirements =
        {
            new[] { new Requirement("돈", 90, p => p.money) },
            new[]
            {
                new Requirement("행복", 70, p => p.happiness),
                new Requirement("인간관계", 60, p => p.relations)
            },
            new[]
            {
                new Requirement("돈", 40, p => p.money),
                new Requirement("지식", 50, p => p.knowledge),
                new Requirement("건강", 60, p => p.health),
                new Requirement("행복", 50, p => p.happiness),
                new Requirement("인간관계", 50, p => p.relations)
            }
        };

        public static bool IsMet(Player player)
        {
            if (player == null) throw new ArgumentNullException(nameof(player));
            return Requirements(player.goal).All(r => r.Score(player) >= r.Minimum);
        }

        public static string Describe(int goal)
        {
            return string.Join(" · ", Requirements(goal).Select(r => $"{r.Label} {r.Minimum} 이상"));
        }

        public static string Progress(Player player)
        {
            if (player == null) throw new ArgumentNullException(nameof(player));
            return string.Join(" · ", Requirements(player.goal).Select(r => $"{r.Label} {r.Score(player)}/{r.Minimum}"));
        }

        static Requirement[] Requirements(int goal)
        {
            if (goal < 0 || goal >= AllRequirements.Length)
                throw new ArgumentOutOfRangeException(nameof(goal));
            return AllRequirements[goal];
        }
    }
}
