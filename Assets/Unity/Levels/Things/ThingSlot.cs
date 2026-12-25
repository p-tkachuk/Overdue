using System;
using Overdue.Levels;

namespace Overdue.Unity.Levels
{
    /// <summary>
    /// Follows what an entity is drawn as: a model, the square, or nothing at all. That can change at any time.
    /// </summary>
    internal sealed class ThingSlot : IDisposable
    {
        private readonly ThingMaker maker;

        // How often it had been given a model when it was looked at last.
        private int modelsGiven;
        private bool isSquare;

        // Null for one that has no model, or one that is not to be seen.
        private LookForm look;

        public ThingSlot(Entity entity, ThingMaker maker)
        {
            Entity = entity;
            this.maker = maker;
        }

        public Entity Entity { get; }

        /// <summary>What it is drawn as after <see cref="Make"/>: this, or the square, or neither.</summary>
        public ModelThing Thing { get; private set; }

        public Square Square { get; private set; }

        /// <summary>
        /// The look of its model, which is chosen anew when it has been given one since the last time; null for none.
        /// </summary>
        public LookForm Choose()
        {
            Look now = Entity.Look;
            if (now.ModelsGiven == modelsGiven)
            {
                return look;
            }

            modelsGiven = now.ModelsGiven;
            isSquare = now.Model == Look.SQUARE;
            LookForm chosen = now.Model == null || isSquare ? null : maker.Models.Get(now.Model);
            if (chosen != look)
            {
                Thing?.Dispose();
                Thing = null;
                look = chosen;
            }

            if (!isSquare)
            {
                Square?.Dispose();
                Square = null;
            }

            return look;
        }

        /// <summary>Makes what it takes to draw it as it is now, unless that is there.</summary>
        public void Make()
        {
            if (Choose() != null)
            {
                Thing ??= maker.Make(Entity, look);
            }
            else if (isSquare)
            {
                Square ??= maker.MakeSquare(Entity);
            }
        }

        public void Dispose()
        {
            Thing?.Dispose();
            Square?.Dispose();
        }
    }
}
