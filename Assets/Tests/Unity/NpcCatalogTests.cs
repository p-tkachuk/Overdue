using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Overdue.Levels;
using Overdue.Tools.Npcs;

namespace Overdue.Tests
{
    /// <summary>The list of the NPC viewer: who is in it, in which group, and what a search finds.</summary>
    public sealed class NpcCatalogTests
    {
        [Test]
        public void ItHasWhoHasAModelByGroupAndFindsThemByEveryWord()
        {
            var catalog = new NpcCatalog(new MadeUpKinds(
                new EntityKind("npc_walker", Nature.Character, "models/walker.md2"),
                new EntityKind("hero", Nature.Member, "models/hero.mda"),
                new EntityKind("monster_blob", Nature.Flyer, "models/blob.md2"),
                new EntityKind("bird", Nature.Flyer, "models/bird.md2", description: "sings"),
                new EntityKind("crate", Nature.Thing, "models/crate.md2"),
                new EntityKind("nothing", Nature.Thing),
                new EntityKind("glow", Nature.Thing, "sprites/glow.sp2"),
                new EntityKind("square", Nature.Thing, "#1")));
            var people = new HashSet<NpcGroup> { NpcGroup.Npc, NpcGroup.Party };
            var others = new HashSet<NpcGroup> { NpcGroup.Enemy, NpcGroup.Other };

            Assert.That(
                catalog.Kinds.Select(kind => (kind.Name, NpcCatalog.GroupOf(kind))),
                Is.EqualTo(new[]
                {
                    ("bird", NpcGroup.Other), ("crate", NpcGroup.Prop), ("hero", NpcGroup.Party),
                    ("monster_blob", NpcGroup.Enemy), ("npc_walker", NpcGroup.Npc),
                }));
            Assert.That(NamesOf(catalog.Find("", people)), Is.EqualTo(new[] { "hero", "npc_walker" }));
            Assert.That(NamesOf(catalog.Find("WALK md2", people)), Is.EqualTo(new[] { "npc_walker" }));
            Assert.That(NamesOf(catalog.Find("walker mda", people)), Is.Empty);
            Assert.That(NamesOf(catalog.Find("flyer sing", others)), Is.EqualTo(new[] { "bird" }));
        }

        private static IEnumerable<string> NamesOf(IEnumerable<EntityKind> kinds) => kinds.Select(kind => kind.Name);

        private sealed class MadeUpKinds : IKinds
        {
            public MadeUpKinds(params EntityKind[] all)
            {
                All = all;
            }

            public IReadOnlyList<EntityKind> All { get; }

            public EntityKind Find(string name) => All.FirstOrDefault(kind => kind.Name == name);
        }
    }
}
