using System.Globalization;
using System.Linq;
using System.Numerics;
using System.Threading;
using NUnit.Framework;
using Overdue.Stories;

namespace Overdue.Tests
{
    /// <summary>The parties that wait while another one is played.</summary>
    internal sealed class PartyWaitingTests : SavedPartyTestBase
    {
        private static readonly (uint, uint, byte[]) BLOCK = PartyBlocks.Waiting(
            (byte)2, (byte)3, "0 Anna Bo -120 45 -8", "Bo", "12 Cleo", "Cleo");

        [Test]
        public void PartiesThatWaitAreRead()
        {
            Party party = Read(BLOCK).Party;

            Assert.That(party.Number, Is.EqualTo(3));
            Assert.That(party.Waiting.Select(one => (one.Number, string.Join("+", one.Members), one.Leader, one.Place)),
                Is.EqualTo(new[] { (0, "Anna+Bo", "Bo", (Vector3?)new Vector3(-120f, 45f, -8f)), (12, "Cleo", "Cleo", null) }));
        }

        // A computer in Sweden writes a minus of its own, and one in Germany a comma.
        [TestCase("")]
        [TestCase("sv-SE")]
        [TestCase("de-DE")]
        public void PartiesThatWaitAreWritten(string computer)
        {
            CultureInfo before = Thread.CurrentThread.CurrentCulture;
            Thread.CurrentThread.CurrentCulture = new CultureInfo(computer);
            try
            {
                UnpackedSave written = Write(story =>
                {
                    var first = new WaitingParty(0) { Leader = "Bo", Place = new Vector3(-120.4f, 45.4f, -7.6f), Yaw = 90f };
                    first.Members.Add("Anna");
                    first.Members.Add("Bo");
                    var second = new WaitingParty(12) { Leader = "Cleo" };
                    second.Members.Add("Cleo");
                    story.Party.Waiting.Add(first);
                    story.Party.Waiting.Add(second);
                    story.Party.Number = 3;
                });

                Assert.That(Only(written, PartyBlocks.WAITING), Is.EqualTo(BLOCK.Item3));
                Assert.That(Again(BLOCK), Is.EqualTo(BLOCK.Item3));
            }
            finally
            {
                Thread.CurrentThread.CurrentCulture = before;
            }
        }

        [Test]
        public void ThereIsNoBlockWhenNobodyWaits()
        {
            Assert.That(Of(Write(story => story.Party.Number = 3), PARTY, PartyBlocks.WAITING), Is.Empty);

            Story story = Read(BLOCK);
            story.Party.Waiting.Clear();
            Assert.That(Of(Write(story), PARTY, PartyBlocks.WAITING), Is.Empty);
        }
    }
}
