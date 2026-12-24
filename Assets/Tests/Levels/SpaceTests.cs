using System.Collections.Generic;
using NUnit.Framework;
using Overdue.Collision;
using Overdue.Levels;

namespace Overdue.Tests
{
    public sealed class SpaceTests
    {
        [Test]
        public void CollisionIsAskedOnceWhenAllAreThere()
        {
            var collision = new CountedCollision();
            ILevels levels = LevelsUnderTest.Create(MadeUpTable.Few(), new MadeUpLights(), collision);

            Level level = levels.Enter(
                new WrittenMap().WithFloor(0f).With("classname", "clerk")
                    .With("classname", "crate", "origin", "99 0 0"),
                new Arrival { Leader = "hero" });

            // The world, the leader, the clerk and the crate.
            Assert.That(collision.CountsOfEntities, Is.EqualTo(new[] { 4 }));
            Assert.That(level.Space, Is.SameAs(collision.Given));
        }

        /// <summary>Notes how many were in a level when it was asked for it.</summary>
        private sealed class CountedCollision : ICollision
        {
            private readonly MadeUpCollision inner = new MadeUpCollision();

            public List<int> CountsOfEntities { get; } = new List<int>();

            public ISpace Given { get; private set; }

            public ISpace Enter(Level level)
            {
                CountsOfEntities.Add(level.Entities.Count);
                Given = inner.Enter(level);
                return Given;
            }
        }
    }
}
