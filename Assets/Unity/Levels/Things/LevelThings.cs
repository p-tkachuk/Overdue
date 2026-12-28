using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Overdue.Chance;
using Overdue.Levels;
using Overdue.Maps;
using Overdue.Models;
using Overdue.Showing;
using UnityEngine;
using MapVector = System.Numerics.Vector3;

namespace Overdue.Unity.Levels
{
    /// <summary>All people and things of a level, which is what has a model, and the pointer among them.</summary>
    internal sealed class LevelThings : IDisposable
    {
        private readonly Level level;
        private readonly PictureShelf pictures;
        private readonly ThingSight sight;
        private readonly ThingMaker maker;

        // One for each entity of the level, by their numbers.
        private readonly List<ThingSlot> slots = new List<ThingSlot>();
        private readonly PointerThing pointer;

        // The squares and cubes that are shown in this frame.
        private readonly FarthestFirst<MadeThing> made = new FarthestFirst<MadeThing>();
        private long frames;

        /// <param name="sight">Looks from the eye before the things are shown.</param>
        /// <param name="pictures">For those of the models.</param>
        /// <param name="dice">For colours that are made by chance.</param>
        /// <param name="parent">Where Unity has the level.</param>
        public LevelThings(
            Level level, ISight sight, ModelSource source, PictureShelf pictures, Shader shader, Dice dice,
            Transform parent)
        {
            this.level = level;
            this.pictures = pictures;
            this.sight = new ThingSight(level, sight);
            maker = new ThingMaker(level, source, pictures, shader, dice, parent);
            pointer = new PointerThing(source.Pointer, maker);
        }

        /// <summary>
        /// Those that have something to draw with all that is seen through. After <see cref="Show"/> they have to be
        /// sorted, and each be told where it is with <see cref="DrawnModel.SortBy"/>.
        /// </summary>
        public FarthestFirst<DrawnModel> Sorted { get; } = new FarthestFirst<DrawnModel>();

        /// <summary>Has all models read that there are, for <see cref="Make"/>.</summary>
        public void AskAhead()
        {
            pointer.AskAhead();
            foreach (Entity thing in level.Entities)
            {
                if (ThingMaker.IsOfFile(thing.Look.Model))
                {
                    maker.Models.Ahead(thing.Look.Model);
                }
            }
        }

        /// <summary>
        /// Makes all that they take, one piece at each step. A step gives <see cref="LevelScene.WAITING"/> when there
        /// is nothing to do but to wait.
        /// </summary>
        public IEnumerable Make()
        {
            while (!maker.Models.IsReady)
            {
                yield return LevelScene.WAITING;
            }

            Follow();
            var looks = new HashSet<LookForm>();
            for (int index = 0; index <= slots.Count; index++)
            {
                LookForm look = index < slots.Count ? slots[index].ChooseAhead() : pointer.Choose();
                if (look != null && looks.Add(look))
                {
                    yield return null;
                }
            }

            Pass[] passes = looks.SelectMany(look => look.Passes).Distinct().ToArray();
            foreach (Pass pass in passes)
            {
                pictures.Ahead(pass.Picture);
            }

            while (!pictures.IsReady)
            {
                yield return LevelScene.WAITING;
            }

            foreach (Pass pass in passes)
            {
                maker.Passes.Get(pass);
                yield return null;
            }

            for (int index = 0; index < slots.Count; index++)
            {
                slots[index].MakeAhead();
                yield return null;
            }

            pointer.Make();
        }

        /// <param name="seconds">The time in the level.</param>
        /// <param name="passed">How many seconds have gone by since the last time.</param>
        /// <param name="share">How far the time is from the last tick to the next.</param>
        /// <param name="camera">Looks from the eye already.</param>
        public void Show(Shown shown, double seconds, float passed, float share, LevelCamera camera)
        {
            Follow();
            Sorted.Clear();
            made.Clear();
            var frame = new ThingFrame(++frames, shown, seconds, passed, share, sight, camera);
            int order = DrawingOrder.FIRST_THING;
            for (int index = 0; index < slots.Count; index++)
            {
                ThingSlot slot = slots[index];
                slot.Follow(frame);
                if (slot.Thing != null)
                {
                    slot.Thing.Show(frame);
                    order = Place(slot.Thing.Drawn, slot.Thing.Number, slot.Thing.SortedAt, order);
                }

                if (slot.Made != null)
                {
                    Show(slot.Made, frame);
                }
            }

            pointer.Make();
            pointer.Show(frame);
            if (pointer.Drawn != null)
            {
                // It counts as a thing with the highest number.
                order = Place(pointer.Drawn, int.MaxValue, shown.Pointer?.Place ?? default, order);
            }

            SortMade(shown.Eye.Place, order);
            maker.SendNumbers();
        }

        public void Dispose()
        {
            foreach (ThingSlot slot in slots)
            {
                slot.Dispose();
            }

            slots.Clear();
            pointer.Dispose();
            maker.Dispose();
        }

        // Gives a model its turn among the others.
        /// <param name="sortedAt">Where it is in the map for what of it is sorted.</param>
        /// <param name="order">For what of it is solid.</param>
        /// <returns>The order for the next one.</returns>
        private int Place(DrawnModel drawn, int number, MapVector sortedAt, int order)
        {
            if (drawn.IsSorted)
            {
                Sorted.Add(drawn, number, sortedAt);
            }

            return drawn.TakeOrders(order);
        }

        private void Show(MadeThing thing, in ThingFrame frame)
        {
            thing.Show(frame);
            if (thing.IsShown)
            {
                made.Add(thing, thing.Number, thing.SortedAt);
            }
        }

        /// <param name="order">For the first one of them.</param>
        private void SortMade(MapVector eye, int order)
        {
            made.Sort(eye);
            for (int index = 0; index < made.Count; index++)
            {
                made[index].SetOrder(order + index);
            }
        }

        // Has a slot for each entity that is in the level now. Those that come later have higher numbers, and no number
        // is given twice.
        private void Follow()
        {
            IReadOnlyList<Entity> entities = level.Entities;
            int at = 0;
            for (int index = 0; index < entities.Count; index++, at++)
            {
                Entity entity = entities[index];
                while (at < slots.Count && slots[at].Entity.Number < entity.Number)
                {
                    LetGo(at);
                }

                if (at == slots.Count || slots[at].Entity != entity)
                {
                    slots.Insert(at, new ThingSlot(entity, maker));
                }
            }

            while (slots.Count > at)
            {
                LetGo(slots.Count - 1);
            }
        }

        private void LetGo(int index)
        {
            slots[index].Dispose();
            slots.RemoveAt(index);
        }
    }
}
