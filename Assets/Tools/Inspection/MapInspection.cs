using System;
using System.Collections.Generic;
using System.Linq;
using Overdue.Levels;
using Overdue.Maps;
using Overdue.Pictures;
using Overdue.Play;
using Overdue.Unity.Space;
using UnityEngine;

namespace Overdue.Tools.Inspection
{
    /// <summary>
    /// The things of one level, as they are drawn over it, pointed at, shown and hidden. It follows the settings and the
    /// level until it is ended: who comes in, leaves or moves is seen in the next frame. With the settings as they are
    /// at first the picture is what it is without any of this.
    /// </summary>
    internal sealed class MapInspection
    {
        private readonly InspectionSettings settings;
        private readonly LevelItems items;
        private readonly ShapeMaker maker;
        private readonly Sight sight;
        private readonly OverlayGroup group;
        private readonly HoverDrawing hover;
        private readonly HiddenThings hidden = new HiddenThings();
        private readonly ScenePicker picker = new ScenePicker();
        private readonly Func<System.Numerics.Vector3, bool> isOutOfSight;
        private readonly Dictionary<SceneCategory, CategoryDrawing> drawings =
            new Dictionary<SceneCategory, CategoryDrawing>();

        // Those of all items, in their order, with what a ray meets of each.
        private readonly Dictionary<SceneItem, ItemShape> shapes = new Dictionary<SceneItem, ItemShape>();
        private readonly List<ItemShape> inOrder = new List<ItemShape>();
        private readonly List<PickTarget> targets = new List<PickTarget>();

        private bool isStale = true;

        public MapInspection(Level level, Parts parts, InspectionSettings settings, Shader fill, Shader lines)
        {
            Level = level;
            this.settings = settings;
            bool IsInvisible(string picture) => parts.Pictures.Get(picture)?.IsInvisible == true;
            items = new LevelItems(level, parts.Levels, parts.Kinds, IsInvisible);
            maker = new ShapeMaker(level.Map, parts);
            sight = new Sight(level, IsInvisible);
            isOutOfSight = sight.IsOutOfSight;
            group = new OverlayGroup(fill, lines);
            var gathered = new Gathered();
            foreach (SceneCategory category in InspectionSettings.Categories)
            {
                drawings.Add(category, new CategoryDrawing(category, group, gathered));
            }

            hover = new HoverDrawing(group, gathered);
            Collect();
            settings.Changed += MarkStale;
        }

        public Level Level { get; }

        public IReadOnlyList<SceneItem> Items => items.All;

        /// <summary>How often <see cref="Items"/> has been another list.</summary>
        public int Round { get; private set; }

        /// <summary>The one pointed at, which is marked; null for none.</summary>
        public SceneItem Hovered { get; set; }

        /// <summary>Follows the level and the settings, and draws. To be called in each frame, after the game.</summary>
        /// <param name="share">How far the time is from the last tick to the next.</param>
        public void Follow(float share)
        {
            if (items.Refresh())
            {
                Collect();
            }

            bool hasHoveredChanged = false;
            ItemShape hovered = ShapeOf(Hovered);
            for (int index = 0; index < inOrder.Count; index++)
            {
                ItemShape shape = inOrder[index];
                if (shape.IsOutdated)
                {
                    Replace(index);
                }
                else if (shape.Follow(share))
                {
                    targets[index] = shape.Target;
                    drawings[shape.Item.Category].Mark(shape);
                    hasHoveredChanged |= shape == hovered;
                }
            }

            if (isStale)
            {
                isStale = false;
                Apply();
            }

            foreach (ItemShape shape in inOrder)
            {
                shape.IsPickable = CanBePointedAt(shape);
            }

            foreach (KeyValuePair<SceneCategory, CategoryDrawing> drawing in drawings)
            {
                drawing.Value.Draw(settings.IsShown(drawing.Key));
            }

            hover.Draw(hovered, hasHoveredChanged);
        }

        /// <summary>
        /// The item that a ray from the eye points at; null for none. What is highlighted is found through walls, and
        /// anything else only where nothing solid is in front of it.
        /// </summary>
        public SceneItem Pick(Ray ray)
        {
            sight.Eye = MapSpace.ToMapPosition(ray.origin);
            int picked = picker.Pick(sight.Eye, MapSpace.ToMapDirection(ray.direction), targets, isOutOfSight);
            return picked < 0 ? null : inOrder[picked].Item;
        }

        /// <summary>Where the middle of an item is, in Unity.</summary>
        public Vector3 MiddleOf(SceneItem item) => shapes.TryGetValue(item, out ItemShape shape)
            ? MapSpace.ToUnityPosition(shape.Middle) : Vector3.zero;

        /// <summary>Shows the level as the game has it again, and destroys what was made for it.</summary>
        public void End()
        {
            settings.Changed -= MarkStale;
            hidden.Hide(Array.Empty<Entity>());
            group.Destroy();
        }

        private ItemShape ShapeOf(SceneItem item) =>
            item != null && shapes.TryGetValue(item, out ItemShape shape) ? shape : null;

        // It gets the shape of the model that it has now.
        private void Replace(int index)
        {
            SceneItem item = inOrder[index].Item;
            ItemShape shape = maker.Make(item);
            shapes[item] = inOrder[index] = shape;
            targets[index] = shape.Target;
            TakeAll();
        }

        // Only noted: one click can change many settings.
        private void MarkStale() => isStale = true;

        // A shape is kept as long as its item.
        private void Collect()
        {
            Round++;
            var kept = new HashSet<SceneItem>(items.All);
            foreach (SceneItem gone in shapes.Keys.Where(item => !kept.Contains(item)).ToList())
            {
                shapes.Remove(gone);
            }

            inOrder.Clear();
            targets.Clear();
            foreach (SceneItem item in items.All)
            {
                if (!shapes.TryGetValue(item, out ItemShape shape))
                {
                    shape = maker.Make(item);
                    shapes.Add(item, shape);
                }

                inOrder.Add(shape);
                targets.Add(shape.Target);
            }

            TakeAll();
        }

        private void TakeAll()
        {
            isStale = true;
            ILookup<SceneCategory, ItemShape> own = inOrder.ToLookup(shape => shape.Item.Category);
            foreach (KeyValuePair<SceneCategory, CategoryDrawing> drawing in drawings)
            {
                drawing.Value.Take(own[drawing.Key]);
            }
        }

        private void Apply()
        {
            foreach (ItemShape shape in inOrder)
            {
                shape.IsHighlighted = settings.IsHighlighted(shape.Item);
            }

            hidden.Hide(inOrder.Where(shape => shape.Item.IsThere && shape.Item.Entity != null
                && InspectionSettings.IsDrawnByGame(shape.Item.Category) && !settings.IsShown(shape.Item.Category))
                .Select(shape => shape.Item.Entity));
            foreach (CategoryDrawing drawing in drawings.Values)
            {
                drawing.Choose();
            }
        }

        // Only what is seen can be pointed at. What the game draws is not seen while the game hides it.
        private bool CanBePointedAt(ItemShape shape)
        {
            SceneItem item = shape.Item;
            return settings.IsShown(item.Category) && (shape.IsHighlighted
                || !InspectionSettings.IsDrawnByGame(item.Category)
                || (!item.Entity.Look.IsHidden && !(shape is PointShape)));
        }
    }
}
