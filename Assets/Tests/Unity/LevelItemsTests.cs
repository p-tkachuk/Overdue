using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using NUnit.Framework;
using Overdue.Levels;
using Overdue.Maps;
using Overdue.Tools.Inspection;

namespace Overdue.Tests
{
    /// <summary>What the map inspector lists of a level, and what it says about it.</summary>
    public sealed class LevelItemsTests
    {
        private const string WALL = "textures/wall";
        private const string CLEAR = "textures/clear";

        [Test]
        public void ItListsWhoIsThereWhoIsNotAndWhatIsNotSeen()
        {
            var map = new WrittenMap(
                new[]
                {
                    Words(("classname", "worldspawn")),
                    Words(("classname", "light"), ("origin", "1 2 3"), ("light", "300")),
                    Words(("classname", "trigger_multiple"), ("model", "*1"), ("target", "gate")),
                    Words(("classname", "path_corner"), ("origin", "9 0 0"), ("targetname", "gate")),
                },
                Cube(Matter.Solid, WALL), Cube(Matter.Solid, CLEAR), Cube(Matter.PlayerFence, WALL));
            var level = new Level(map);
            level.Add(map.Things[0]);
            Entity zone = level.Add(map.Things[2]);
            zone.Look.Body = 1;
            level.Add(map.Things[3]);
            var items = new LevelItems(level, null, new NoKinds(), picture => picture == CLEAR);

            Assert.That(items.All.Select(item => (item.Category, item.Form, item.Title)), Is.EqualTo(new[]
            {
                (SceneCategory.TriggerZone, ItemForm.Volume, "trigger_multiple"),
                (SceneCategory.Marker, ItemForm.Point, "Path point \"gate\""),
                (SceneCategory.Light, ItemForm.Point, "Light 300"),
                (SceneCategory.InvisibleWall, ItemForm.Volume, "Unseen solid"),
                (SceneCategory.InvisibleWall, ItemForm.Volume, "Fence"),
            }));
            Assert.That(items.All[0].Details, Has.Some.EqualTo("Targets: gate (path_corner)"));
            Assert.That(items.All[1].Details, Has.Some.EqualTo("Targeted by: trigger_multiple"));
            Assert.That(items.All[4].Faces.Select(face => face.Length), Is.EqualTo(new[] { 4, 4, 4, 4, 4, 4 }));

            SceneItem kept = items.All[1];
            Assert.That(items.Refresh(), Is.False);
            level.Remove(zone);
            Assert.That(items.Refresh(), Is.True);
            Assert.That(items.All, Has.Member(kept));
            Assert.That(items.All.Single(item => item.Category == SceneCategory.AbsentAtStart).IsThere, Is.False);
        }

        [Test]
        public void TheLeaderIsNotOfTheMapAndIsNotListed()
        {
            var map = new WrittenMap(new[] { Words(("classname", "worldspawn")) }, Cube(Matter.Solid, WALL));
            var level = new Level(map);
            level.Add(map.Things[0]);
            var items = new LevelItems(level, null, new NoKinds(), _ => false);

            level.Leader = level.Add(Words(("classname", "path_corner"), ("origin", "9 0 0")));
            items.Refresh();
            Assert.That(items.All, Is.Empty);

            level.Add(Words(("classname", "path_corner"), ("origin", "9 0 0")));
            items.Refresh();
            Assert.That(items.All, Has.Count.EqualTo(1));
        }

        private static Dictionary<string, string> Words(params (string Key, string Word)[] words) =>
            words.ToDictionary(word => word.Key, word => word.Word, StringComparer.OrdinalIgnoreCase);

        // 64 wide, around the middle of the map.
        private static Solid Cube(Matter matter, string picture) => new Solid(
            matter,
            new[] { Vector3.UnitX, Vector3.UnitY, Vector3.UnitZ }.SelectMany(axis => new[] { axis, -axis })
                .Select(normal => new SolidSide(normal, 32f, picture)).ToArray());

        private sealed class NoKinds : IKinds
        {
            public IReadOnlyList<EntityKind> All => Array.Empty<EntityKind>();

            public EntityKind Find(string name) => null;
        }

        /// <summary>A map of a few things, whose world has the solids, and another body the first of them.</summary>
        private sealed class WrittenMap : IMap
        {
            private static readonly Vector3 CORNER = new Vector3(32f);

            public WrittenMap(IReadOnlyList<IReadOnlyDictionary<string, string>> things, params Solid[] solids)
            {
                Things = things;
                Bodies = new[]
                {
                    new Body(-CORNER, CORNER, solids), new Body(-CORNER, CORNER, new[] { solids[0] }),
                };
            }

            public string Name => "madeup";

            public IReadOnlyList<IReadOnlyDictionary<string, string>> Things { get; }

            public string ThingsText => string.Empty;

            public IReadOnlyList<Body> Bodies { get; }

            public IReadOnlyList<Face> Faces => Array.Empty<Face>();

            public IReadOnlyList<FogBody> Fogs => Array.Empty<FogBody>();

            public ILightmaps Light() => throw new NotSupportedException();

            public ISight Sight() => throw new NotSupportedException();

            public Vector3 LightAt(Vector3 place, Lights lights) => Vector3.Zero;
        }
    }
}
