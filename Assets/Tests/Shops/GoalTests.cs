using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Overdue.Parties;
using Overdue.Shops;
using Overdue.Stories;

namespace Overdue.Tests
{
    /// <summary>The list of goals: section 3 of the spec.</summary>
    public sealed class GoalTests : ShopTestBase
    {
        [Test]
        public void GoalsStandInTheOrderInWhichTheyWereGivenAndTheGeneralOnesFirst()
        {
            Give("Buy Bread", "Stay Alive", "See The Harbour", "Get Rich");

            Assert.That(
                Written(Quests.Goals(Story.Quests)), Is.EqualTo("Live on.|Be rich.|Bread, please.|The harbour."));
        }

        [TestCase("lower town", "Live on.|Bread, please.")]
        [TestCase("Harbour", "Live on.|The harbour.")]
        [TestCase("Nowhere", "Live on.")]
        public void OnlyThoseOfAnAreaAndTheGeneralOnes(string area, string expected)
        {
            Give("Buy Bread", "Stay Alive", "See The Harbour");

            Assert.That(Written(Quests.Goals(Story.Quests, area)), Is.EqualTo(expected));
        }

        [Test]
        public void PartsStandBelowTheirGoalWhateverTheirArea()
        {
            Give("Buy Bread", "Find The Baker", "Ask A Child", "Find Money");

            Assert.That(
                Written(Quests.Goals(Story.Quests, "Lower Town")),
                Is.EqualTo("Bread, please.(The baker.(Ask somebody.)|Some money.)"));
            Assert.That(Quests.Goals(Story.Quests)[0].Parts[1].Name, Is.EqualTo("Find Money"));
            Assert.That(Quests.Goals(Story.Quests, "harbour"), Is.Empty);
        }

        [Test]
        public void WhatIsDoneIsNotListed()
        {
            Give("Buy Bread", "Find The Baker", "Ask A Child", "Find Money", "Get Rich");
            Quests.Complete(Story, "Find The Baker");
            Assert.That(Written(Quests.Goals(Story.Quests)), Is.EqualTo("Be rich.|Bread, please.(Some money.)"));

            Quests.Complete(Story, "Buy Bread");
            Assert.That(Written(Quests.Goals(Story.Quests)), Is.EqualTo("Be rich."));
        }

        [Test]
        public void WhatIsToDoBelowADonePartIsListedWhereItWas()
        {
            Give("Buy Bread", "Find The Baker");
            Quests.Complete(Story, "Find The Baker");
            Give("Ask A Child", "Find Money");
            Assert.That(
                Written(Quests.Goals(Story.Quests)), Is.EqualTo("Bread, please.((Ask somebody.)|Some money.)"));
            Goal baker = Quests.Goals(Story.Quests)[0].Parts[0];
            Assert.That((baker.Name, baker.Text), Is.EqualTo(("Find The Baker", (string)null)));

            Give("Knock Twice");
            Quests.Complete(Story, "Ask A Child");
            Assert.That(Written(Quests.Goals(Story.Quests)), Is.EqualTo("Bread, please.(Some money.)"));

            Give("Come Back");
            Assert.That(
                Written(Quests.Goals(Story.Quests)), Is.EqualTo("Bread, please.((((Later.)))|Some money.)"));

            Quests.Complete(Story, "Buy Bread");
            Give("Find The Oven");
            Assert.That(Quests.Goals(Story.Quests), Is.Empty);
        }

        [Test]
        public void APartWithoutItsGoalIsNotListed()
        {
            Give("Find Money", "Buy Bread");
            Assert.That(Written(Quests.Goals(Story.Quests)), Is.EqualTo("Bread, please."));

            Quests.Cancel(Story.Quests, "Buy Bread");
            Assert.That(Quests.Goals(Story.Quests), Is.Empty);
        }

        [Test]
        public void ACancelledPartIsNotListed()
        {
            Give("Buy Bread", "Find The Baker", "Find Money");
            Quests.Cancel(Story.Quests, "Find The Baker");

            Assert.That(Written(Quests.Goals(Story.Quests)), Is.EqualTo("Bread, please.(Some money.)"));
        }

        [Test]
        public void WhatHasNoRecordIsNotListed()
        {
            Give("Nothing Known");

            Assert.That(Quests.Goals(Story.Quests), Is.Empty);
        }

        [Test]
        public void ACircleOfPartsEnds()
        {
            Give("Buy Bread", "Find The Baker");
            Story.Quests.Find("Find The Baker").Parts.Add("Buy Bread");
            Story.Quests.Find("Buy Bread").Parts.Add("Buy Bread");

            Goal bread = Quests.Goals(Story.Quests)[0];
            Assert.That(bread.Parts[0].Text, Is.EqualTo("The baker."));
            Quests.Complete(Story, "Buy Bread");
            Assert.That(Story.Quests.All.All(one => one.IsDone), Is.True);
        }

        private protected override void Fill()
        {
            void Add(string name, params string[] words) => Records.Add(RecordKind.Quest, name, words);
            Add("Stay Alive", "area", "General", "desc", "Live on.");
            Add("Get Rich", "area", "general", "desc", "Be rich.");
            Add("Buy Bread", "area", "Lower Town", "desc", "Bread, please.");
            Add("Find The Baker", "area", "harbour", "desc", "The baker.", "quest_parent", "Buy Bread");
            Add("Ask A Child", "area", "lower town", "desc", "Ask somebody.", "quest_parent", "Find The Baker");
            Add("Knock Twice", "area", "harbour", "desc", "Knock.", "quest_parent", "Ask A Child");
            Add("Come Back", "area", "harbour", "desc", "Later.", "quest_parent", "Knock Twice");
            Add("Find The Oven", "area", "harbour", "desc", "The oven.", "quest_parent", "Buy Bread");
            Add("Find Money", "area", "lower town", "desc", "Some money.", "quest_parent", "Buy Bread");
            Add("See The Harbour", "area", "harbour", "desc", "The harbour.");
        }

        // The texts of a list, the parts of each in brackets behind it.
        private static string Written(IEnumerable<Goal> goals) => string.Join(
            "|", goals.Select(one => one.Text + (one.Parts.Count > 0 ? $"({Written(one.Parts)})" : string.Empty)));

        private void Give(params string[] names)
        {
            foreach (string name in names)
            {
                Quests.Give(Story.Quests, name);
            }
        }
    }
}
