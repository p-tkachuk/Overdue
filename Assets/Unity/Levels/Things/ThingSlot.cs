using System;
using Overdue.Levels;

namespace Overdue.Unity.Levels
{
    /// <summary>
    /// Follows what an entity is drawn as: a model of a file, one that is in none, or nothing at all. That can change
    /// at any time.
    /// </summary>
    internal sealed class ThingSlot : IDisposable
    {
        private readonly ThingMaker maker;

        // How the model was written for which a look was chosen last; null before the first time. The look stays that
        // of this model while the entity has another one with which nobody has seen it yet.
        private string written;

        // Null for a model that is not there, or that is not to be seen.
        private LookForm look;

        // Whether the look was only chosen to get ready, and a condition decided. By now that may give another one, so
        // it is chosen anew as soon as the entity can be seen.
        private bool isForecast;

        public ThingSlot(Entity entity, ThingMaker maker)
        {
            Entity = entity;
            this.maker = maker;
        }

        public Entity Entity { get; }

        /// <summary>
        /// What it is drawn as after <see cref="Follow"/> or <see cref="MakeAhead"/>: this, or <see cref="Made"/>, or
        /// neither.
        /// </summary>
        public ModelThing Thing { get; private set; }

        /// <summary>For one whose model is in no file.</summary>
        public MadeThing Made { get; private set; }

        /// <summary>
        /// The look that its model would have now, to get ready for it; null for none. It counts as chosen only when no
        /// condition decides about it, as then it stays the same.
        /// </summary>
        public LookForm ChooseAhead()
        {
            string model = Entity.Look.Model;
            if (!ThingMaker.IsOfFile(model))
            {
                return null;
            }

            if (model != written)
            {
                isForecast = Choose(model);
            }

            return look;
        }

        /// <summary>Makes what it most likely takes to draw it, unless that is there.</summary>
        public void MakeAhead()
        {
            ChooseAhead();
            Make();
        }

        /// <summary>
        /// Makes what it takes to draw it in a frame, unless that is there. In the first one in which it can be seen
        /// with a model, hidden or not and wherever the camera looks, the look is chosen that it keeps with this model.
        /// </summary>
        public void Follow(in ThingFrame frame)
        {
            string model = Entity.Look.Model;
            if (ThingMaker.IsOfFile(model) && (isForecast || model != written)
                && frame.Sight.CanSee(Entity, frame.Share))
            {
                Choose(model);
                isForecast = false;
            }
            else if (frame.GoesByDrawn(Entity))
            {
                // How far it reaches is only known once it is there.
                ChooseAhead();
            }

            Make();
        }

        public void Dispose()
        {
            LetGoOfThing();
            LetGoOfMade();
        }

        /// <returns>Whether the look could be another one at another time.</returns>
        private bool Choose(string model)
        {
            LookForm chosen = maker.Models.Get(model, out bool canChange);
            if (chosen != look)
            {
                LetGoOfThing();
            }

            look = chosen;
            written = model;
            return canChange;
        }

        private void Make()
        {
            string model = Entity.Look.Model;
            if (look != null && model == written)
            {
                Thing ??= maker.Make(Entity, look);
            }
            else
            {
                LetGoOfThing();
            }

            if (Made != null && Made.Model != model)
            {
                LetGoOfMade();
            }

            if (Made == null && ThingMaker.IsMade(model))
            {
                Made = maker.MakeWithoutFile(Entity);
            }
        }

        private void LetGoOfThing()
        {
            Thing?.Dispose();
            Thing = null;
        }

        private void LetGoOfMade()
        {
            Made?.Dispose();
            Made = null;
        }
    }
}
