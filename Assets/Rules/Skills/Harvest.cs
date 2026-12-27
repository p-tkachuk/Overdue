using System;
using Overdue.Dialogs;
using Overdue.Levels;
using Overdue.Models;
using Overdue.Mystech;
using Overdue.Stories;

namespace Overdue.Skills
{
    /// <summary>The nests and the flowers of a level: what they give, and how they rest after it.</summary>
    internal sealed class Harvest
    {
        /// <summary>The command that harvests a nest or gives a bug.</summary>
        public const string GET_BUG = "getbug";

        // The words of a nest. A flower has the last one.
        private const string KIND = "target";
        private const string COUNT = "count";
        private const string SPREAD = "random";
        private const string REST = "wait";

        // Where the answers go.
        private const string BUG_ANSWER = "@getbug_result";
        private const string BUG_KIND = "@getbug_type$";
        private const string FLOWER_ANSWER = "@getflower_result";

        private const int GIVEN = 0;
        private const int RESTS = 1;
        private const int NOT_CAUGHT = 2;

        private const double TICKS_IN_SECOND = 10.0;
        private const float ALPHA_AT_REST = 0.33f;

        private readonly Level level;
        private readonly Story story;
        private readonly IBugs bugs;
        private readonly IDialogsRun dialogs;
        private readonly MissingLog missing;

        public Harvest(Level level, Story story, IBugs bugs, IDialogsRun dialogs, MissingLog missing)
        {
            this.level = level;
            this.story = story;
            this.bugs = bugs;
            this.dialogs = dialogs;
            this.missing = missing;
        }

        // What the player has just clicked on; null for nothing. The number 0 is the world's.
        private Entity PointedAt => dialogs.PointedAt == 0 ? null : level.Find(dialogs.PointedAt);

        /// <summary>Has the nest that the player clicked on give a bug.</summary>
        public void GetBug()
        {
            Entity nest = PointedAt;
            if (nest != null && TryHarvest(nest, BUG_ANSWER))
            {
                CatchBug(nest.Word(KIND), (int)nest.Number(COUNT), (float)nest.Number(SPREAD));
            }
        }

        /// <summary>Gives the party a bug, if the box takes it.</summary>
        /// <param name="kind">The name of its kind, which is answered as it is.</param>
        /// <param name="spread">How far chance leads away from the count of its nodes.</param>
        public void CatchBug(string kind, int count, float spread = 0f)
        {
            int? number = bugs.KindOf(kind);
            if (number == null)
            {
                missing.Add(GET_BUG, $"kind of bug \"{kind}\"");
                return;
            }

            bool isCaught = bugs.Catch(story, number.Value, count, spread);
            dialogs.Set(BUG_KIND, kind);
            dialogs.Set(BUG_ANSWER, isCaught ? GIVEN : NOT_CAUGHT);
        }

        /// <summary>Has the flower that the player clicked on give a petal.</summary>
        public void GetFlower()
        {
            Entity flower = PointedAt;
            if (flower != null && TryHarvest(flower, FLOWER_ANSWER))
            {
                bugs.AddPetal(story);
                dialogs.Set(FLOWER_ANSWER, GIVEN);
            }
        }

        /// <summary>Wakes up what has rested long enough.</summary>
        public void Tick()
        {
            // By number, as going through them in the other way leaves garbage.
            for (int index = 0; index < level.Entities.Count; index++)
            {
                Entity entity = level.Entities[index];
                if (entity.RestsUntil != 0 && entity.RestsUntil <= level.Ticks)
                {
                    entity.RestsUntil = 0;
                    entity.Look.Blend = Blend.Covers;
                    entity.Look.Alpha = 1f;
                }
            }
        }

        // Whether it gives something now. It rests from then on; if it rests already, that is answered.
        private bool TryHarvest(Entity entity, string answer)
        {
            if (level.Ticks < entity.RestsUntil)
            {
                dialogs.Set(answer, RESTS);
                return false;
            }

            entity.RestsUntil = level.Ticks + (long)Math.Ceiling(entity.Number(REST) * TICKS_IN_SECOND);
            entity.Look.Blend = Blend.Adds;
            entity.Look.Alpha = ALPHA_AT_REST;
            return true;
        }
    }
}
