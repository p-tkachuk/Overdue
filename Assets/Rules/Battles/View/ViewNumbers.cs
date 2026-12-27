using Overdue.Basics;

namespace Overdue.Battles
{
    /// <summary>What a battle's layout says of its view, in units and degrees.</summary>
    internal readonly struct ViewNumbers
    {
        private const string RADIUS = "volumeradius";
        private const string HEIGHT = "volumeheight";
        private const string SIDE_GAP = "camsidegap";
        private const string TOP_GAP = "camtopgap";
        private const string SPEED = "cammovemult";
        private const string YAW_BESIDE = "camyaw";
        private const string IDLE_DEPTH = "camidleoffset";

        // What counts without the words.
        private const float USUAL_SIZE = 256f;
        private const float USUAL_GAP = 16f;
        private const float USUAL_SPEED = 2f;
        private const float USUAL_YAW_BESIDE = 15f;

        // The share of a glide goes by a time, which is this through the speed.
        private const float TIME_OF_GLIDE = 0.5f;
        private const float TIME_WITHOUT_SPEED = 0.125f;

        private readonly float radius;
        private readonly float halfHeight;
        private readonly float sideGap;
        private readonly float topGap;

        /// <param name="arena">The block of the battle as a whole.</param>
        public ViewNumbers(Block arena)
        {
            radius = Read(arena, RADIUS, USUAL_SIZE);
            halfHeight = Read(arena, HEIGHT, USUAL_SIZE) / 2f;
            sideGap = Read(arena, SIDE_GAP, USUAL_GAP);
            topGap = Read(arena, TOP_GAP, USUAL_GAP);
            Speed = Read(arena, SPEED, USUAL_SPEED);
            YawBeside = Read(arena, YAW_BESIDE, USUAL_YAW_BESIDE);
            IdleDepth = Read(arena, IDLE_DEPTH, 0f);
        }

        private ViewNumbers(in ViewNumbers arena, Block spot)
        {
            radius = arena.radius;
            halfHeight = arena.halfHeight;
            sideGap = Read(spot, SIDE_GAP, arena.sideGap);
            topGap = Read(spot, TOP_GAP, arena.topGap);
            Speed = Read(spot, SPEED, arena.Speed);
            YawBeside = Read(spot, YAW_BESIDE, arena.YawBeside);
            IdleDepth = Read(spot, IDLE_DEPTH, arena.IdleDepth);
        }

        /// <summary>How fast it goes round: the share of the way in a second.</summary>
        public float Speed { get; }

        /// <summary>How many degrees beside a spot it stands when it looks from its side.</summary>
        public float YawBeside { get; }

        /// <summary>How far below the middle it looks when nothing is looked at.</summary>
        public float IdleDepth { get; }

        /// <summary>How far from the middle it stands; below 0 for the other side of it.</summary>
        public float FromMiddle => radius - sideGap;

        /// <summary>How high over the middle it stands; below 0 for under it.</summary>
        public float OverMiddle => halfHeight - topGap;

        /// <summary>How much of the way to its goal it glides in each frame, whatever its length.</summary>
        public float ShareOfGlide
        {
            get
            {
                float time = Speed == 0f ? TIME_WITHOUT_SPEED : TIME_OF_GLIDE / Speed;
                // Slowly at both ends: 0 at 0, a half at a half, and 1 at 1.
                return time >= 1f ? 1f : time * time * (3f - 2f * time);
            }
        }

        /// <summary>The same with what the block of a spot says instead. The size stays that of the arena.</summary>
        public ViewNumbers With(Block spot) => new ViewNumbers(this, spot);

        private static float Read(Block block, string word, float without) =>
            block.Words.TryGetValue(word, out string text) ? (float)LeadingNumber.Of(text) : without;
    }
}
