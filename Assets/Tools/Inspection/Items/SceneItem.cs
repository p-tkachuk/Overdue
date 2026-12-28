using System;
using System.Collections.Generic;
using System.Numerics;
using Overdue.Levels;

namespace Overdue.Tools.Inspection
{
    /// <summary>What stands for an item in the picture.</summary>
    public enum ItemForm
    {
        /// <summary>The model of its entity.</summary>
        Model,

        /// <summary>The faces of the map's body that its entity is.</summary>
        Body,

        /// <summary>Something that takes up room: a zone, a wall that is not seen, or a fog.</summary>
        Volume,

        /// <summary>A small marker at one place.</summary>
        Point,
    }

    /// <summary>
    /// One thing in a level that the inspector can show, highlight and describe: an entity, something that the map
    /// writes about and that is not there, or a wall that is not seen.
    /// </summary>
    public sealed class SceneItem
    {
        private readonly Func<IReadOnlyList<string>> describe;

        /// <param name="entity">Null for what is only in the map.</param>
        /// <param name="isThere">Whether the entity is in the level that is played.</param>
        /// <param name="describe">Asked each time that somebody wants to know more about it.</param>
        public SceneItem(
            SceneCategory category, ItemForm form, string title, Func<IReadOnlyList<string>> describe,
            Entity entity = null, bool isThere = true)
        {
            Category = category;
            Form = form;
            Title = title;
            Entity = entity;
            IsThere = isThere;
            this.describe = describe;
        }

        public SceneCategory Category { get; }

        public ItemForm Form { get; }

        /// <summary>A short name for the thing, shown first when it is pointed at.</summary>
        public string Title { get; }

        /// <summary>Further lines to show when it is pointed at, as things are now.</summary>
        public IReadOnlyList<string> Details => describe();

        public Entity Entity { get; }

        /// <summary>What is written about it; null for a wall that is not seen.</summary>
        public IReadOnlyDictionary<string, string> Words => Entity?.Words ?? OfMap;

        /// <summary>What the map writes about one without an entity; null for a wall that is not seen.</summary>
        public IReadOnlyDictionary<string, string> OfMap { get; set; }

        public bool IsThere { get; }

        /// <summary>Whether the game itself draws it, when it is not hidden.</summary>
        public bool IsDrawn { get; set; }

        /// <summary>
        /// The sides of a <see cref="ItemForm.Volume"/>, as convex polygons, where the map has them: they go with its
        /// entity if it has one.
        /// </summary>
        public IReadOnlyList<Vector3[]> Faces { get; set; } = Array.Empty<Vector3[]>();

        /// <summary>Where a <see cref="ItemForm.Point"/> without an entity is.</summary>
        public Vector3 Place { get; set; }

        /// <summary>Whether what is written about it suggests that something happens when it is used or touched.</summary>
        public bool IsProbablyInteractive { get; set; }

        /// <summary>The map an exit leads to; null when it is no exit.</summary>
        public string ExitMap { get; set; }

        /// <summary>The name of the start in that map; null for its usual one.</summary>
        public string ExitStart { get; set; }
    }
}
