using System;

namespace IFLife
{
    public static class LifeBoard
    {
        public const int TileCount = 40;
        public const int StageCount = 6;

        static readonly int[] Boundaries = { 0, 7, 14, 21, 28, 34, TileCount };

        public static int Start(int stage)
        {
            ValidateStage(stage);
            return Boundaries[stage - 1];
        }

        public static int Checkpoint(int stage)
        {
            ValidateStage(stage);
            return Boundaries[stage] - 1;
        }

        public static int StageAt(int tile)
        {
            if (tile < 0 || tile >= TileCount)
                throw new ArgumentOutOfRangeException(nameof(tile), "Board tile must be in the range 0–39.");

            for (int stage = StageCount; stage > 1; stage--)
                if (tile >= Boundaries[stage - 1])
                    return stage;

            return 1;
        }

        static void ValidateStage(int stage)
        {
            if (stage < 1 || stage > StageCount)
                throw new ArgumentOutOfRangeException(nameof(stage), "Board stage must be in the range 1–6.");
        }
    }
}
