using System;

namespace Overdue.Timing
{
    /// <summary>The time everything goes by. Play moves it on once a frame; everybody else reads it.</summary>
    public sealed class Clock
    {
        /// <summary>The seconds of one tick.</summary>
        public const float TICK = 0.1f;

        // Since the last tick; always less than one.
        private double sinceTick;

        /// <summary>The seconds of the game's time in this frame: 0 while it stands still, at most a tick.</summary>
        public float Seconds { get; private set; }

        /// <summary>The same for a battle, whose time can stand still by itself.</summary>
        public float BattleSeconds { get; private set; }

        /// <summary>The seconds that really passed, for menus and fades.</summary>
        public float RealSeconds { get; private set; }

        /// <summary>The game's time since the program began.</summary>
        public double Now { get; private set; }

        /// <summary>The seconds that really passed since the program began, for what goes to and fro in menus.</summary>
        public double RealNow { get; private set; }

        /// <summary>Whether a tick is due in this frame. There is never more than one.</summary>
        public bool IsTick { get; private set; }

        /// <summary>How far the time is from the last tick to the next, 0 to 1.</summary>
        public float Share => (float)(sinceTick / TICK);

        /// <summary>How fast the game's time runs; 1 as usual.</summary>
        public float Rate { get; set; } = 1f;

        /// <summary>One frame. Asked by Play alone, and by tests.</summary>
        /// <param name="isStill">Whether the game's time stands still, and a battle's with it.</param>
        /// <param name="isBattleStill">Whether only a battle's does.</param>
        public void Advance(float realSeconds, bool isStill, bool isBattleStill)
        {
            RealSeconds = realSeconds;
            RealNow += realSeconds;
            Seconds = isStill ? 0f : Math.Clamp(realSeconds * Rate, 0f, TICK);
            BattleSeconds = isBattleStill ? 0f : Seconds;
            Now += Seconds;
            sinceTick += Seconds;
            IsTick = sinceTick >= TICK;
            if (IsTick)
            {
                sinceTick -= TICK;
            }
        }
    }
}
