using System.Linq;
using System.Threading.Tasks;
using NUnit.Framework;
using Overdue.Levels;

namespace Overdue.Tests
{
    public sealed class ThreadTests
    {
        [Test]
        public void SeveralCanEnterAtOnce()
        {
            const int CRATES = 300;
            ILevels levels = LevelsUnderTest.Create(MadeUpTable.Few(), new MadeUpLights());
            var map = new WrittenMap();
            for (int index = 0; index < CRATES; index++)
            {
                map.With("classname", "crate", "spawncondition", "(one==1)&&(!two)", "origin", $"{index} 0 0");
            }

            var arrival = new Arrival { Variable = name => name == "one" ? 1f : 0f };
            var isRight = new bool[100];
            Parallel.For(0, isRight.Length, turn =>
            {
                Level level = levels.Enter(map, arrival);
                isRight[turn] = Enumerable.Range(0, CRATES).All(index => level.Find(index + 2)?.Place.X == index);
            });

            Assert.That(isRight, Is.All.True);
        }
    }
}
