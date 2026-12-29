using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Overdue.Parties;
using Overdue.Stories;

namespace Overdue.Tests
{
    /// <summary>Giving and doing quests: section 2 of the spec.</summary>
    public sealed class QuestTests : ShopTestBase
    {
        private static readonly string[] ALL_OF_THE_TOWN =
            { "Light The Town", "Mend The Lamp", "Find Oil", "Find A Wick", "Tell The Guard" };

        private IEnumerable<string> Given => Story.Quests.All.Select(one => one.Name);

        private IEnumerable<string> Done => Story.Quests.All.Where(one => one.IsDone).Select(one => one.Name);

        [Test]
        public void AQuestIsGivenOnce()
        {
            Quests.Give(Story.Quests, "find oil");
            Quests.Give(Story.Quests, "Buy Bread");
            Quests.Give(Story.Quests, "Find Oil");

            Assert.That(Given, Is.EqualTo(new[] { "Find Oil", "Buy Bread" }));
            Assert.That(Done, Is.Empty);
        }

        [Test]
        public void ADoneQuestThatIsGivenAgainStaysDone()
        {
            Quests.Give(Story.Quests, "Buy Bread");
            Quests.Complete(Story, "Buy Bread");
            Quests.Give(Story.Quests, "Buy Bread");

            Assert.That(Done, Is.EqualTo(new[] { "Buy Bread" }));
        }

        [Test]
        public void AQuestBringsThoseThatComeWithIt()
        {
            Quests.Give(Story.Quests, "Light The Town");

            Assert.That(Given, Is.EqualTo(ALL_OF_THE_TOWN));
            Assert.That(Story.Quests.All[0].Parts, Is.EqualTo(new[] { "Mend The Lamp", "Tell The Guard" }));
            Assert.That(Story.Quests.All[1].Parts, Is.EqualTo(new[] { "Find Oil", "Find A Wick" }));
        }

        [Test]
        public void AQuestBecomesAPartOfOneThatWasGivenBefore()
        {
            Quests.Give(Story.Quests, "Buy Bread");
            Quests.Give(Story.Quests, "Find The Baker");

            Assert.That(Story.Quests.All[0].Parts, Is.EqualTo(new[] { "Find The Baker" }));
        }

        [Test]
        public void AQuestThatIsGivenBeforeItsParentIsNoPart()
        {
            Quests.Give(Story.Quests, "Find Oil");
            Quests.Give(Story.Quests, "Mend The Lamp");

            Assert.That(Given, Is.EqualTo(new[] { "Find Oil", "Mend The Lamp", "Find A Wick" }));
            Assert.That(Story.Quests.All[1].Parts, Is.EqualTo(new[] { "Find A Wick" }));
        }

        [Test]
        public void WithTheMendAQuestTakesUpItsPartsThatWereGivenBefore()
        {
            Choices.MendsGoals = true;
            Quests.Give(Story.Quests, "Find Oil");
            Quests.Give(Story.Quests, "Mend The Lamp");

            Assert.That(Given, Is.EqualTo(new[] { "Find Oil", "Mend The Lamp", "Find A Wick" }));
            Assert.That(Story.Quests.All[1].Parts, Is.EqualTo(new[] { "Find Oil", "Find A Wick" }));
        }

        [Test]
        public void AQuestWithoutARecordIsRemembered()
        {
            Quests.Give(Story.Quests, "Nothing Known");
            Assert.That(Story.Quests.Find("nothing known").IsDone, Is.False);

            Quests.Complete(Story, "NOTHING KNOWN");
            Assert.That(Story.Quests.Find("Nothing Known").IsDone, Is.True);
            Assert.That(Rules.Gained, Is.Empty);
        }

        [Test]
        public void AQuestIsDoneWithAllOfItsParts()
        {
            Quests.Give(Story.Quests, "Light The Town");
            Quests.Give(Story.Quests, "Buy Bread");
            Quests.Complete(Story, "light the town");

            Assert.That(Done, Is.EqualTo(ALL_OF_THE_TOWN));
        }

        [Test]
        public void APartIsDoneByItself()
        {
            Quests.Give(Story.Quests, "Light The Town");
            Quests.Complete(Story, "Mend The Lamp");

            Assert.That(Done, Is.EqualTo(new[] { "Mend The Lamp", "Find Oil", "Find A Wick" }));
        }

        [Test]
        public void WhatIsBelowADoneQuestStaysAsItIs()
        {
            Quests.Give(Story.Quests, "Light The Town");
            Quests.Cancel(Story.Quests, "Find Oil");
            Quests.Complete(Story, "Mend The Lamp");
            Quests.Give(Story.Quests, "Find Oil");
            Story.Worth.PerQuestShare = 100f;

            Quests.Complete(Story, "Light The Town");
            Assert.That(Story.Quests.Find("Light The Town").IsDone, Is.True);
            Assert.That(Story.Quests.Find("Find Oil").IsDone, Is.False);
            Assert.That(Rules.Gained, Is.Empty);
        }

        [Test]
        public void EachQuestThatIsDoneGivesItsExperienceToTheParty()
        {
            var paco = new Member("Paco");
            Story.Party.Members.Add(paco);
            Story.Party.Others.Add(new Member("Boots"));
            Story.Worth.PerQuestShare = 50.5f;
            Quests.Give(Story.Quests, "Mend The Lamp");
            Quests.Complete(Story, "Find Oil");
            Assert.That(Rules.Gained, Is.EqualTo(new[] { ("Rho", 50), ("Paco", 50) }));

            Rules.Gained.Clear();
            Quests.Complete(Story, "Mend The Lamp");
            Assert.That(Rules.Gained.OrderBy(one => one), Is.EqualTo(new[] { ("Paco", 151), ("Rho", 151) }));
            Assert.That((Rho.Experience, paco.Experience), Is.EqualTo((201, 201)));
        }

        [TestCase("Buy Bread")]
        [TestCase("Nothing Known")]
        [TestCase(null)]
        public void WhatWasNotGivenOrIsDoneGivesNothing(string name)
        {
            Story.Worth.PerQuestShare = 100f;
            Quests.Give(Story.Quests, "Buy Bread");
            Quests.Complete(Story, "Buy Bread");
            Rules.Gained.Clear();

            Quests.Complete(Story, name);
            Assert.That(Rules.Gained, Is.Empty);
            Assert.That(Given, Is.EqualTo(new[] { "Buy Bread" }));
        }

        [TestCase("")]
        [TestCase(null)]
        public void WithoutANameNoQuestIsGiven(string name)
        {
            Quests.Give(Story.Quests, name);
            Assert.That(Story.Quests.All, Is.Empty);
        }

        [Test]
        public void ACancelledQuestIsGoneAndItsPartsStay()
        {
            Quests.Give(Story.Quests, "Light The Town");
            Quests.Cancel(Story.Quests, "mend the lamp");
            Assert.That(Given, Is.EqualTo(new[] { "Light The Town", "Find Oil", "Find A Wick", "Tell The Guard" }));

            Quests.Cancel(Story.Quests, "Nothing Known");
            Assert.That(Given.Count(), Is.EqualTo(4));

            Quests.Give(Story.Quests, "Mend The Lamp");
            Assert.That(Given.Last(), Is.EqualTo("Mend The Lamp"));
            Assert.That(Story.Quests.All[0].Parts, Is.EqualTo(new[] { "Mend The Lamp", "Tell The Guard" }));
        }

        private protected override void Fill()
        {
            void Add(string name, params string[] words) => Records.Add(RecordKind.Quest, name, words);
            Add("Light The Town", "area", "general", "sub_quest", "Mend The Lamp;Tell The Guard");
            Add(
                "Mend The Lamp", "area", "general", "quest_parent", "Light The Town", "sub_quest",
                "Find Oil;Find A Wick", "xp_shares", "3");
            Add("Find Oil", "area", "general", "quest_parent", "Mend The Lamp", "xp_shares", "1");
            Add("Find A Wick", "area", "general", "quest_parent", "Mend The Lamp");
            Add("Tell The Guard", "area", "general", "quest_parent", "Light The Town");
            Add("Buy Bread", "area", "general", "xp_shares", "1");
            Add("Find The Baker", "area", "general", "quest_parent", "Buy Bread");
        }
    }
}
