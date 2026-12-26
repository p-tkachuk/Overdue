using System.Collections.Generic;
using System.Numerics;
using Overdue.Levels;
using Overdue.Models;
using Overdue.Timing;

namespace Overdue.Scenes
{
    /// <summary>
    /// Which lamp shines on whom. All whose kind has it have that of the level, but those to whom a script has given
    /// one of their own.
    /// </summary>
    internal sealed class Lamps
    {
        // Those with a lamp of their own, and who that is; nobody for a lamp that stays as it is.
        private readonly List<(Entity Whose, Entity Source)> own = new List<(Entity, Entity)>();
        private readonly Level level;
        private readonly Clock clock;

        public Lamps(Level level, Clock clock)
        {
            this.level = level;
            this.clock = clock;
        }

        /// <summary>Somebody gets a lamp of his own.</summary>
        public void Give(Entity whose, Lamp lamp)
        {
            Forget(whose);
            own.Add((whose, null));
            Set(whose, lamp);
        }

        /// <summary>From now on somebody else is his lamp, wherever both go.</summary>
        public void Give(Entity whose, Entity source)
        {
            Forget(whose);
            own.Add((whose, source));
        }

        /// <summary>He has no lamp of his own any more.</summary>
        public void TakeAway(Entity whose)
        {
            Forget(whose);
            Set(whose, HasThatOfLevel(whose) ? level.Lamp : null);
        }

        /// <summary>
        /// He is lit again as he was once, and by no lamp of his own. That of the level can be another one by now.
        /// </summary>
        public void GiveBack(Entity whose, in Lighting before)
        {
            Forget(whose);
            whose.Look.Lighting = new Lighting(
                before.Number, before.Color, HasThatOfLevel(whose) ? level.Lamp : before.Lamp);
        }

        /// <summary>The level gets another lamp.</summary>
        public void GiveLevel(Lamp lamp)
        {
            level.Lamp = lamp;
            foreach (Entity entity in level.Entities)
            {
                if (HasThatOfLevel(entity) && !own.Exists(one => one.Whose == entity))
                {
                    Set(entity, lamp);
                }
            }
        }

        /// <summary>Those who are somebody's lamp shine from where they are now.</summary>
        public void Show()
        {
            for (int at = own.Count - 1; at >= 0; at--)
            {
                (Entity whose, Entity source) = own[at];
                if (!level.Has(whose))
                {
                    own.RemoveAt(at);
                }
                else if (source != null && level.Has(source))
                {
                    Shine(source, whose);
                }
                else if (source != null)
                {
                    TakeAway(whose);
                }
            }
        }

        private static bool HasThatOfLevel(Entity entity) => entity.Kind != null && entity.Kind.HasLamp;

        private static void Set(Entity whose, Lamp lamp)
        {
            Lighting lighting = whose.Look.Lighting;
            whose.Look.Lighting = new Lighting(lighting.Number, lighting.Color, lamp);
        }

        private void Shine(Entity source, Entity whose)
        {
            Vector3 color = source.Look.Lighting.Color * source.Look.Scale.X;
            Vector3 way = Drawn.PlaceOf(source, clock.Share) - Drawn.PlaceOf(whose, clock.Share);

            // Whoever gets another lamp is lit anew, which takes time.
            Lamp now = whose.Look.Lighting.Lamp;
            if (now == null || now.Color != color || now.Direction != way)
            {
                Set(whose, new Lamp(color, way));
            }
        }

        private void Forget(Entity whose) => own.RemoveAll(one => one.Whose == whose);
    }
}
