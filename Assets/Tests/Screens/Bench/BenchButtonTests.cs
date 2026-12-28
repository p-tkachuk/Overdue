using NUnit.Framework;
using Overdue.Mystech;
using Overdue.Screens;
using Overdue.Stories;

namespace Overdue.Tests
{
    /// <summary>The leaf, the bin, the arrows, the button that empties a device, and the field for its name.</summary>
    [TestFixture]
    public sealed class BenchButtonTests
    {
        private BenchStage stage;

        [SetUp]
        public void SetUp() => stage = new BenchStage();

        [Test]
        public void ABugGrows()
        {
            stage.Add(0, Nodes.Red);
            BoxedBug bug = stage.Add(0, Nodes.Yellow), other = stage.Add(0, Nodes.Green);
            stage.Open();
            stage.Take(bug);

            stage.Click(stage.Leaf);
            Assert.That(bug.Bug.Nodes, Is.EqualTo(Nodes.White | Nodes.Red | Nodes.Yellow));
            Assert.That(stage.Desk.Story.Bugs.Petals, Is.EqualTo(4));
            Assert.That(stage.InHand, Is.EqualTo("Ant 3, Ant 3"));
            Assert.That(stage.Told, Is.EqualTo("BugGrew 2 | plant_eat"));
            Assert.That(stage.Leaf.IsDim, Is.False);
            Assert.That(stage.Bench.Filled, Is.Null);
            Assert.That(other.Bug.Count, Is.EqualTo(2));
        }

        [Test]
        public void TheLeafRefuses()
        {
            BoxedBug bug = stage.Add(0, Nodes.None);
            stage.Open();
            stage.Take(bug);

            stage.Rules.IsLikeAnother = true;
            stage.Click(stage.Leaf);
            Assert.That(stage.Told, Is.EqualTo("BugWouldNotBeUnique 2 | failure"));
            stage.Rules.IsLikeAnother = false;
            stage.Desk.Story.Bugs.Petals = 0;
            stage.Click(stage.Leaf);
            Assert.That(stage.Told, Is.EqualTo("YouDontHaveAnyLifeflowerPetals 2 | failure"));
            Assert.That(stage.InHand, Is.EqualTo("Ant 1, Ant 1"));
            Assert.That(stage.Leaf.IsDim, Is.False);
        }

        [Test]
        public void TheLastPetalMakesTheLeafDim()
        {
            BoxedBug bug = stage.Add(0, Nodes.None);
            stage.Desk.Story.Bugs.Petals = 1;
            stage.Open();
            stage.Take(bug);

            stage.Click(stage.Leaf);
            Assert.That(stage.Told, Is.EqualTo("BugGrew 2 | plant_eat"));
            Assert.That(stage.Leaf.IsDim, Is.True);
            Assert.That(stage.Bin.IsDim, Is.False);
        }

        [Test]
        public void AFullBugMakesTheLeafDim()
        {
            BoxedBug bug = stage.Add(0, Nodes.All & ~Nodes.Red);
            stage.Open();
            stage.Take(bug);

            stage.Click(stage.Leaf);
            Assert.That(bug.Bug.Count, Is.EqualTo(7));
            Assert.That(stage.Leaf.IsDim, Is.True);
        }

        [Test]
        public void TheLeafGoesByThePlaceThatTheBugHad()
        {
            // The grown bug goes behind the other one, which has its place then and only six nodes.
            BoxedBug bug = stage.Add(0, Nodes.All & ~Nodes.Yellow), other = stage.Add(0, Nodes.All & ~Nodes.Red);
            stage.Open();
            stage.Take(bug);

            stage.Click(stage.Leaf);
            Assert.That(stage.Desk.Story.Bugs.Of(0), Is.EqualTo(new[] { other, bug }));
            Assert.That(bug.Bug.Count, Is.EqualTo(7));
            Assert.That(stage.Leaf.IsDim, Is.False);
            stage.Machine.Heard();
            stage.Click(stage.Leaf);
            Assert.That(stage.Told, Is.EqualTo("YouDontHaveAnyLifeflowerPetals 2 | failure"));
        }

        [Test]
        public void HeLetsABugGo()
        {
            BoxedBug bug = stage.Add(0, Nodes.None), other = stage.Add(0, Nodes.Red);
            stage.Open();
            stage.Take(bug);

            stage.Click(stage.Bin);
            Assert.That(stage.Desk.Story.Bugs.Of(0), Is.EqualTo(new[] { other }));
            Assert.That(stage.InHand, Is.EqualTo("none, none"));
            Assert.That(stage.Told, Is.EqualTo("Released(Ant) 2 | "));
            Assert.That((stage.Leaf.IsDim, stage.Bin.IsDim), Is.EqualTo((true, true)));
        }

        [Test]
        public void HeEmptiesTheDevice()
        {
            BoxedBug inHand = stage.Add(0, Nodes.None);
            stage.Add(1, Nodes.Red, stage.Big, Seat.InSlot(1, 1));
            stage.Add(2, Nodes.None, stage.Big, Seat.OnNode(1));
            BoxedBug small = stage.Add(3, Nodes.None, stage.Small, Seat.InSlot(0, 0));
            stage.Open();
            stage.Take(inHand);

            stage.Click(stage.ClearButton);
            Assert.That(stage.Rules.On(stage.Big, Seat.InSlot(1, 1)), Is.Null);
            Assert.That(stage.Rules.On(stage.Big, Seat.OnNode(1)), Is.Null);
            Assert.That(stage.Rules.On(stage.Small, Seat.InSlot(0, 0)), Is.SameAs(small));
            Assert.That(stage.Bench.Watched, Is.Null);
            Assert.That(stage.InHand, Is.EqualTo("Ant 1, Ant 1"));
            Assert.That(stage.Told, Is.EqualTo("PickedUp(Ant). 2 | plant_eat"), "nothing is said");

            stage.Click(stage.ClearButton);
            Assert.That(stage.Machine.Heard(), Is.EqualTo("plant_eat"), "also when it is empty");
        }

        [Test]
        public void ArrowsGoThroughTheDevices()
        {
            Thing third = stage.Host("Third", 2);
            stage.Add(0, Nodes.None, third, Seat.InSlot(0, 1));
            stage.Add(1, Nodes.None, stage.Big, Seat.InSlot(2, 0));
            BoxedBug bug = stage.Add(2, Nodes.None);
            stage.Open();
            stage.Take(bug);

            stage.Click(stage.NextArrow);
            Assert.That((stage.Bench.Device, stage.Bench.Watched), Is.EqualTo((stage.Small, (Seat?)null)));
            Assert.That(stage.Told, Is.EqualTo("PickedUp(Cicada). 2 | select_yes"));
            Assert.That(stage.Field.Text, Is.EqualTo("the Small"));
            stage.Click(stage.NextArrow);
            Assert.That((stage.Bench.Device, stage.Bench.Watched), Is.EqualTo((third, (Seat?)Seat.InSlot(0, 1))));
            stage.Click(stage.NextArrow);
            Assert.That((stage.Bench.Device, stage.Bench.Watched),
                Is.EqualTo((stage.Big, (Seat?)Seat.InSlot(2, 0))));
            stage.Click(stage.PreviousArrow);
            Assert.That(stage.Bench.Device, Is.SameAs(third));
            stage.Click(stage.PreviousArrow);
            Assert.That(stage.Bench.Device, Is.SameAs(stage.Small));
            Assert.That(stage.InHand, Is.EqualTo("Cicada 1, Cicada 1"));
            Assert.That(stage.Machine.Heard(),
                Is.EqualTo("select_yes select_yes select_yes select_yes"));
        }

        [Test]
        public void HeNamesTheDevice()
        {
            stage.Open();
            Assert.That(stage.Field.Text, Is.EqualTo("the Big"));
            stage.Click(stage.Field);
            stage.Field.Text = "Mine";
            Assert.That(stage.Big.Find(OwnValue.GIVEN_NAME), Is.Null, "not before he is done");

            stage.Click(stage.NextArrow);
            Assert.That(stage.Big.Find(OwnValue.GIVEN_NAME).Text, Is.EqualTo("Mine"));
            Assert.That(stage.Small.Find(OwnValue.GIVEN_NAME), Is.Null);
            Assert.That((stage.Field.Text, stage.Field.Mark, stage.Field.First), Is.EqualTo(("the Small", 0, 0)));

            stage.Click(stage.PreviousArrow);
            Assert.That(stage.Field.Text, Is.EqualTo("Mine"));

            stage.Click(stage.NextArrow);
            stage.Click(stage.Field);
            stage.Field.Text = "Another";
            stage.PointAt(BenchSpot.InBox(0, 0));
            Assert.That(stage.Small.Find(OwnValue.GIVEN_NAME).Text, Is.EqualTo("Another"));
            Assert.That(stage.Big.Find(OwnValue.GIVEN_NAME).Text, Is.EqualTo("Mine"));
        }

        [Test]
        public void EvenAnEmptyNameCounts()
        {
            stage.Open();
            stage.PointAt(stage.Field);
            stage.PointAt(BenchSpot.InBox(0, 0));
            Assert.That(stage.Big.Find(OwnValue.GIVEN_NAME).Text, Is.EqualTo("the Big"), "though he typed nothing");

            stage.Click(stage.Field);
            stage.Field.Text = string.Empty;
            stage.PointAt(BenchSpot.InBox(0, 0));
            Assert.That(stage.Big.Find(OwnValue.GIVEN_NAME).Text, Is.Empty);
        }

        [Test]
        public void ANameThatIsNotDoneGoesWithThePage()
        {
            stage.Open();
            stage.Click(stage.Field);
            stage.Field.Text = "Mine";
            stage.Field.Mark = 4;

            stage.Hide();
            stage.Show();
            Assert.That(stage.Big.Find(OwnValue.GIVEN_NAME), Is.Null);
            Assert.That((stage.Field.Text, stage.Field.Mark), Is.EqualTo(("the Big", 0)));
        }
    }
}
