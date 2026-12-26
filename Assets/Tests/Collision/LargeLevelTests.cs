using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Numerics;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using NUnit.Framework;
using Overdue.Collision;
using Overdue.Levels;
using Overdue.Maps;
using static Overdue.Tests.MadeUpPlace;
using static Overdue.Tests.MadeUpSolids;

namespace Overdue.Tests
{
    /// <summary>A level as large as the largest, and broken maps.</summary>
    public sealed class LargeLevelTests
    {
        private const int MOVES = 1000;
        private const int ROUNDS = 20;

        // Of one of each question: what section 7 asks for, together.
        private const double MOST_MICROSECONDS = 240;

        private static readonly Vector3 LOWEST = new Vector3(-16, -16, 0);
        private static readonly Vector3 HIGHEST = new Vector3(16, 16, 64);

        [Test]
        public void NoQuestionLeavesGarbage()
        {
            MadeUpPlace place = MakeLarge();
            var found = new List<Entity>();
            Ask(place.Space, found, new Random(1));
            Ask(place.Space, found, new Random(2));

            Assert.That(GarbageOf(place.Space, found, new Random(2)), Is.EqualTo(0));
        }

        [Test]
        public void ItIsNotSlow()
        {
            Assert.That(MicrosecondsOf(MakeLarge().Space).Single(), Is.LessThan(MOST_MICROSECONDS));
        }

        [Test]
        public void WhatIsFarOffCostsLittle()
        {
            // The same questions in the same surroundings, and nine times as much elsewhere.
            double[] best = MicrosecondsOf(new MadeUpPlace(Blocks(400)).Space, new MadeUpPlace(Blocks(4000)).Space);

            Assert.That(best[1], Is.LessThan(3 * best[0]));
        }

        [Test]
        public void NoneOfManySolidsIsLeftOut()
        {
            Solid[] solids = Blocks(4000);
            var place = new MadeUpPlace(solids);

            foreach (Solid solid in solids)
            {
                Vector3 middle = (LowestOf(solid) + HighestOf(solid)) / 2;
                Vector3 top = middle + new Vector3(0, 0, 10);

                AssertNear(place.Look(top + new Vector3(0, 0, 50), middle).Place, top + new Vector3(0, 0, GAP));
                Assert.That(place.Space.At(middle), Is.EqualTo(Matter.Solid));
            }
        }

        [Test]
        public void TwoSpacesOfALevelCanBeAskedAtOnce()
        {
            MadeUpPlace place = MakeLarge();
            float expected = Ask(place.Space, new List<Entity>(), new Random(3));
            ICollision collision = CollisionUnderTest.Create();
            ISpace[] spaces = { collision.Enter(place.Level), collision.Enter(place.Level) };

            Task<float>[] asked = Array.ConvertAll(
                spaces, space => Task.Run(() => Ask(space, new List<Entity>(), new Random(3))));

            Assert.That(asked[0].Result, Is.EqualTo(expected));
            Assert.That(asked[1].Result, Is.EqualTo(expected));
        }

        [Test]
        public void TwoLevelsOfAMapCanBeAskedAtOnceWhileOneChanges()
        {
            MadeUpPlace place = MakeLarge();
            float expected = Ask(place.Space, new List<Entity>(), new Random(3));
            var other = new Level(place.Level.Map);
            Entity door = other.Add(new Dictionary<string, string>());
            door.Look.Body = 1;
            door.Stops = Stops.Body;
            ICollision collision = CollisionUnderTest.Create();
            ISpace otherSpace = collision.Enter(other);
            ISpace space = collision.Enter(place.Level);
            var from = new Vector3(20, -100, -200);

            Task<float> asked = Task.Run(() => Ask(space, new List<Entity>(), new Random(3)));
            for (int turn = 0; turn < MOVES; turn++)
            {
                door.PutAt(new Vector3(0, 0, -200 - turn % 10), new Vector3(0, turn % 4 * 90, 0));
                Meeting meeting = otherSpace.Move(from, from + new Vector3(0, 200, 0), LOWEST, HIGHEST, All);
                Assert.That(meeting.IsStopped, Is.EqualTo(turn % 4 == 0), $"after {turn} turns");
            }

            Assert.That(asked.Result, Is.EqualTo(expected));
        }

        [Test]
        public void ASolidWithoutRoomAndABodyWithoutSolidsDoNoHarm()
        {
            Solid broken = Block(new Vector3(60, -20, 40), new Vector3(50, 20, 30));
            var place = new MadeUpPlace(Floor(0), broken);
            place.AddBody(new Vector3(-60, 0, 0), Vector3.Zero);
            place.AddBody(new Vector3(-60, 0, 0), new Vector3(10, 20, 30));
            place.AddBody(new Vector3(-100, 0, 0), new Vector3(10, 20, 30), broken);
            Vector3 aside = new Vector3(-300, 200, 5);

            place.Walk(new Vector3(-200, 0, 5), new Vector3(200, 0, 5));
            place.Space.At(new Vector3(55, 0, 35));

            AssertWentAllTheWay(place.Walk(new Vector3(300, 200, 5), aside), aside);
        }

        // By itself, as handing the number to Assert makes garbage too, and optimised code may do that first.
        [MethodImpl(MethodImplOptions.NoInlining)]
        private static long GarbageOf(ISpace space, List<Entity> found, Random random)
        {
            long before = GC.GetAllocatedBytesForCurrentThread();
            Ask(space, found, random);
            return GC.GetAllocatedBytesForCurrentThread() - before;
        }

        // What one of each question takes: the best of some rounds, as other programs may take a part of the time.
        private static double[] MicrosecondsOf(params ISpace[] spaces)
        {
            var found = new List<Entity>();
            double[] best = spaces.Select(_ => double.PositiveInfinity).ToArray();
            for (int turn = 0; turn < ROUNDS * spaces.Length; turn++)
            {
                int index = turn % spaces.Length;
                var clock = Stopwatch.StartNew();
                Ask(spaces[index], found, new Random(2));
                best[index] = Math.Min(best[index], clock.Elapsed.TotalMilliseconds * 1000 / MOVES);
            }

            return best;
        }

        // Rounds of a short move, a far one, a point and a box. Gives a sum of all answers.
        private static float Ask(ISpace space, List<Entity> found, Random random)
        {
            float sum = 0;
            for (int move = 0; move < MOVES; move++)
            {
                var from = new Vector3(random.Next(2000), random.Next(2000), random.Next(1000));
                var way = new Vector3(random.Next(-20, 21), random.Next(-20, 21), random.Next(-20, 21));
                var all = new Obstacles(Matter.Solid, Matter.Solid | Matter.Somebody);
                Meeting near = space.Move(from, from + way, LOWEST, HIGHEST, all);
                Meeting far = space.Move(from, from + way * 40, Vector3.Zero, Vector3.Zero, all);
                space.FindTouched(from + LOWEST, from + HIGHEST, Stops.Box, found);
                sum += near.Share + far.Share + (int)space.At(from) % 7 + found.Count;
            }

            return sum;
        }

        // Blocks with room between them, 400 where the questions are and each 400 more beside those.
        private static Solid[] Blocks(int count)
        {
            var solids = new Solid[count];
            for (int index = 0; index < count; index++)
            {
                int hall = index / 400;
                var corner = new Vector3(index % 20 - hall % 2 * 20, index / 20 % 20, index % 10 - hall / 2 * 10) * 100;
                solids[index] = Block(corner, corner + new Vector3(30 + index % 7, 40, 20));
            }

            return solids;
        }

        // 4,000 blocks where the questions are, 400 somebodies and 100 doors that stand at any angle.
        private static MadeUpPlace MakeLarge()
        {
            var solids = new List<Solid>();
            for (int index = 0; index < 4000; index++)
            {
                var corner = new Vector3(index % 20, index / 20 % 20, index / 400) * 100;
                solids.Add(Block(corner, corner + new Vector3(30 + index % 7, 40, 20)));
            }

            var place = new MadeUpPlace(solids.ToArray());
            Solid door = Block(new Vector3(0, -2, 0), new Vector3(48, 2, 40));
            for (int index = 0; index < 500; index++)
            {
                var stands = new Vector3(index % 20 * 100 + 60, index / 20 * 80 + 60, index % 9 * 100 + 25);
                if (index % 5 == 0)
                {
                    place.AddBody(stands, new Vector3(0, index * 7, index % 2 * 90), door);
                }
                else
                {
                    place.AddSomebody(stands);
                }
            }

            return place;
        }
    }
}
