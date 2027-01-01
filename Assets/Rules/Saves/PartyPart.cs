using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Overdue.Levels;
using Overdue.Stories;

namespace Overdue.Saves
{
    /// <summary>
    /// The party: its money, everybody with a record, what it carries, who leads, the battles that it has fought, and
    /// its quests.
    /// </summary>
    internal sealed class PartyPart : SinglePart
    {
        // Says that battles come next. Without any there is not even their count.
        private const int BATTLES_FOLLOW = -1159913905;

        public PartyPart()
            : base(BlockKinds.MEMBERS)
        {
        }

        public override IEnumerable<byte[]> Write(Story story, Level level) =>
            Write(story, level, story.Party.Members);

        /// <summary>
        /// The same for a save without a level, in which the leader stands first. The original takes the player from
        /// everybody who stands before the leader, gives him to nobody, and crashes when there is none.
        /// </summary>
        public IEnumerable<byte[]> WriteAlone(Story story, Level level) =>
            Write(story, level, story.Party.Members.OrderBy(one => one != story.Party.Leader).ToList());

        /// <param name="members">Those in the party, in the order of the file.</param>
        private static IEnumerable<byte[]> Write(Story story, Level level, IList<Member> members)
        {
            Party party = story.Party;
            var block = new BlockBuilder().Whole(party.Money);
            WriteMembers(block, members, party, level);
            WriteMembers(block, party.Others, party, level);
            SavedThing.WriteAll(block, party.Things);
            block.Text(party.Leader?.Name);
            WriteBattles(block, story.Fought);
            SavedThing.WriteAll(block, story.Quests.All.Select(SavedQuest.Write).ToArray());
            return new[] { block.Bytes(party.Unread ?? Array.Empty<byte>()).ToArray() };
        }

        protected override void Read(PieceReader reader, Story story)
        {
            Party party = story.Party;
            party.Money = reader.Whole();
            ReadMembers(reader, party.Members);
            ReadMembers(reader, party.Others);
            SavedThing.ReadAll(reader, party.Things);
            party.Leader = FindLeader(party, reader.Text());
            if (reader.Passes(BATTLES_FOLLOW))
            {
                ReadBattles(reader, story.Fought);
            }

            var quests = new List<Thing>();
            SavedThing.ReadAll(reader, quests);
            foreach (Thing quest in quests)
            {
                story.Quests.All.Add(SavedQuest.Read(quest));
            }

            // Also zeros, as they would be missing in the next save.
            party.Unread = reader.IsAtEnd ? null : reader.Rest().Copy();
        }

        private static void ReadMembers(PieceReader reader, IList<Member> to)
        {
            for (int left = reader.Count(); left > 0; left--)
            {
                to.Add(SavedMember.Read(reader));
            }
        }

        private static void ReadBattles(PieceReader reader, IList<FoughtBattle> to)
        {
            for (int left = reader.Count(); left > 0; left--)
            {
                string name = reader.Text();
                to.Add(new FoughtBattle(name, reader.Byte() != 0));
            }
        }

        // The first one when the name is that of none; null when nobody is in the party.
        private static Member FindLeader(Party party, string name) =>
            party.Members.FirstOrDefault(one => string.Equals(one.Name, name, StringComparison.OrdinalIgnoreCase))
                ?? party.Members.FirstOrDefault();

        private static void WriteMembers(BlockBuilder block, IList<Member> members, Party party, Level level)
        {
            block.Whole(members.Count);
            foreach (Member member in members)
            {
                SavedMember.Write(block, member, PlaceOf(member, party, level));
            }
        }

        private static void WriteBattles(BlockBuilder block, IList<FoughtBattle> battles)
        {
            if (battles.Count == 0)
            {
                return;
            }

            block.Whole(BATTLES_FOLLOW).Whole(battles.Count);
            foreach (FoughtBattle battle in battles)
            {
                block.Text(battle.Name).Byte(battle.IsRepeated ? 1 : 0);
            }
        }

        // The record of somebody who walks in the level does not know where he is by now.
        private static Vector3 PlaceOf(Member member, Party party, Level level) =>
            Companions.Find(member, party, level)?.Place ?? member.Place;
    }
}
