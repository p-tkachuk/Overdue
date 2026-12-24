using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using NUnit.Framework;
using Overdue.Maps;

namespace Overdue.Tests
{
    /// <summary>What the bodies of a map are made of.</summary>
    public sealed class SolidTests
    {
        private const int SOLID = 1;

        private MadeUpMap map;

        [SetUp]
        public void MakeMap() => map = new MadeUpMap { Solids = new MadeUpFileSolids() };

        [Test]
        public void ASolidHasItsFlagsAndItsSidesInTheirOrder()
        {
            Vector3 slanting = Vector3.Normalize(new Vector3(1f, 2f, -2f));
            int bricks = map.AddFinish("bricks\\wall");
            int glass = map.AddFinish("town/glass");
            map.Solids.SetLeaves(0, new[]
            {
                map.Solids.Add(
                    0x8010002, (Vector3.UnitX, 64f, glass), (-Vector3.UnitZ, -8.5f, -1), (slanting, 12.25f, bricks),
                    (-Vector3.UnitX, 32f, glass)),
            });

            Solid solid = SolidsOf(0).Single();

            Assert.That(solid.Matter, Is.EqualTo((Matter)0x8010002), "Flags without a name stay too.");
            Assert.That(solid.Sides.Select(side => (side.Normal, side.Distance)), Is.EqualTo(new[]
            {
                (Vector3.UnitX, 64f), (-Vector3.UnitZ, -8.5f), (slanting, 12.25f), (-Vector3.UnitX, 32f),
            }));
            Assert.That(solid.Sides.Select(side => side.Picture), Is.EqualTo(new[]
            {
                "textures/town/glass", null, "textures/bricks/wall", "textures/town/glass",
            }));
        }

        [Test]
        public void EachBodyHasThoseThatItsOwnLeavesName()
        {
            int[] numbers = Enumerable.Range(0, 7).Select(AddSolid).ToArray();
            map.Solids.SetLeaves(0, new[] { numbers[5], numbers[1] }, new int[0], new[] { numbers[1], numbers[0] });
            map.Solids.SetLeaves(2, new[] { numbers[6], numbers[3] }, new[] { numbers[3] });

            Assert.That(Distances(0), Is.EqualTo(new[] { 0f, 1f, 5f }), "Once each, in the order of their numbers.");
            Assert.That(Distances(1), Is.Empty, "A body can be made of nothing.");
            Assert.That(Distances(2), Is.EqualTo(new[] { 3f, 6f }));
        }

        [Test]
        public void ABodyCanBeASingleLeaf()
        {
            map.Solids.SetLeaves(1, new[] { AddSolid(0), AddSolid(1) });

            Assert.That(Distances(0), Is.Empty);
            Assert.That(Distances(1), Is.EqualTo(new[] { 0f, 1f }));
        }

        [Test]
        public void ManyLeavesUnderEachOtherAreNoTrouble()
        {
            const int COUNT = 20000;
            int one = AddSolid(0);
            int other = AddSolid(1);
            map.Solids.SetLeaves(
                0, Enumerable.Range(0, COUNT).Select(leaf => new[] { leaf == COUNT - 1 ? other : one }).ToArray());

            Assert.That(Distances(0), Is.EqualTo(new[] { 0f, 1f }));
        }

        private int AddSolid(int distance) => map.Solids.Add(SOLID, (Vector3.UnitX, distance, -1));

        private IReadOnlyList<Solid> SolidsOf(int body) => new MadeUpLevel().Read(map).Bodies[body].Solids;

        private IEnumerable<float> Distances(int body) => SolidsOf(body).Select(solid => solid.Sides.Single().Distance);
    }
}
