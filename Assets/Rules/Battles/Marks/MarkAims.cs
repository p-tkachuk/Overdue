using System;
using System.Collections.Generic;
using System.Numerics;
using Overdue.Levels;
using Overdue.Timing;

namespace Overdue.Battles
{
    /// <summary>Marks at whom, or at which spot, the player aims.</summary>
    internal sealed class MarkAims
    {
        // The alpha comes and goes about its middle, by so much.
        private const double ALPHA = 0.5, ALPHA_SWING = 0.2;

        // How fast it does, in radians a second.
        private const double ALPHA_SPEED = 10.0;

        // How many degrees a cross turns in a second.
        private const double CROSS_SPEED = 100.0;

        private static readonly Vector3 KIND = new Vector3(0f, 1f, 0f), HARMFUL = new Vector3(1f, 0f, 0f);

        private readonly IPlayersChoice choice;
        private readonly Clock clock;
        private readonly MarkWalls walls;
        private readonly MarkSteps steps;
        private readonly MarkGlide glide = new MarkGlide();

        public MarkAims(IPlayersChoice choice, Clock clock, MarkWalls walls, MarkSteps steps)
        {
            this.choice = choice;
            this.clock = clock;
            this.walls = walls;
            this.steps = steps;
        }

        private bool IsRefused =>
            choice.Aimed == Aimed.Refused || choice.Aimed == Aimed.TooFar || choice.Aimed == Aimed.NotClear;

        /// <summary>One frame of a fight.</summary>
        public void Add(Battle battle)
        {
            Entity aimedAt = Target()?.Body;
            if (aimedAt != null)
            {
                glide.Follow(aimedAt);
            }

            if (choice.IsWholeSide)
            {
                AddSide(battle.AimedAt);
            }
            else if (choice.AimedIcon >= 0 || choice.AimedFace >= 0)
            {
                Add(glide.Box, IsRefused);
            }
            else if (choice.Asked?.Spot != null && battle.AimedSpot != null)
            {
                steps.Add(choice.Asked.Spot, battle.AimedSpot);
            }
        }

        private static Fighter At(IReadOnlyList<Fighter> all, int place) => place < all.Count ? all[place] : null;

        /// <summary>To whom the box glides; null while it stays.</summary>
        private Fighter Target()
        {
            if (choice.AimedIcon >= 0)
            {
                return choice.Asked == null ? null : At(choice.Icons, choice.AimedIcon);
            }

            return choice.AimedFace >= 0 ? At(choice.Party, choice.AimedFace) : null;
        }

        // An aim at one of the other side, which is left from another choice, does not count for this one.
        private void AddSide(IList<Fighter> all)
        {
            if (all.Count == 0)
            {
                return;
            }

            bool isAtOne = (all[0].Side == Side.Enemy ? choice.AimedIcon : choice.AimedFace) >= 0;
            foreach (Fighter one in all)
            {
                if (one.Body != null)
                {
                    Add(MarkBox.Of(one.Body), isAtOne && IsRefused);
                }
            }
        }

        private void Add(MarkBox box, bool isRefused)
        {
            double alpha = ALPHA - ALPHA_SWING * Math.Cos(ALPHA_SPEED * clock.Now);
            var color = new Vector4(choice.IsKind ? KIND : HARMFUL, (float)alpha);
            if (isRefused)
            {
                walls.AddCross(box, color, CROSS_SPEED * MarkAngles.TimeOf(clock.Now));
            }
            else
            {
                walls.AddRing(box, color);
            }
        }
    }
}
