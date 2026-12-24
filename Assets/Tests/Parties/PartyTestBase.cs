using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Overdue.Parties;
using Overdue.Stories;

namespace Overdue.Tests
{
    /// <summary>A new party and the rules, with the records of <see cref="MadeUpData.RECORDS"/>.</summary>
    public abstract class PartyTestBase
    {
        private protected IGameRecords Records { get; private set; }

        private protected IMembers Members { get; private set; }

        private protected IThings Things { get; private set; }

        private protected Party Party { get; private set; }

        [SetUp]
        public void Make() => Use(new MadeUpData());

        private protected void Use(MadeUpData data)
        {
            var made = new PartiesUnderTest(data);
            Records = made.Records;
            Members = made.Members;
            Things = made.Things;
            Party = new Party();
        }

        /// <summary>A member of the party, at a level.</summary>
        private protected Member Join(string name, int level = 1)
        {
            Assert.That(Members.Join(Party, name), Is.True);
            Member member = Party.Find(name);
            Members.SetLevel(member, level);
            return member;
        }

        /// <summary>Gives the party a thing and puts it on a member.</summary>
        private protected Thing Wear(Member member, string name)
        {
            Assert.That(Things.Give(Party, name), Is.True);
            Assert.That(Things.PutOn(Party, member, Party.Things.Last()), Is.True);
            return member.Worn.Last();
        }

        private protected static IEnumerable<string> Names(IEnumerable<Member> members) =>
            members.Select(one => one.Name);

        private protected static IEnumerable<(string, int)> Listed(IEnumerable<Thing> things) =>
            things.Select(one => (one.Name, one.Count));

        private protected static IEnumerable<string> Names(IEnumerable<Thing> things) => things.Select(one => one.Name);
    }
}
