using System.Collections.Generic;
using System.Linq;
using Overdue.Parties;
using Overdue.Stories;
using Overdue.Tools.Flying;

namespace Overdue.Tools.DebugMenu
{
    /// <summary>Where a character stands to the party.</summary>
    internal enum Standing
    {
        Leads,
        IsIn,

        /// <summary>Not in the party, but with a record.</summary>
        IsOut,

        /// <summary>In another party of the level, which waits.</summary>
        Waits,

        /// <summary>Without a record, as nobody has met them yet.</summary>
        Unmet,
    }

    /// <summary>One of the game's characters.</summary>
    internal sealed class Person
    {
        public Person(GameRecord record, Member member, Standing standing)
        {
            Record = record;
            Member = member;
            Standing = standing;
        }

        public GameRecord Record { get; }

        public string Name => Record.Name;

        /// <summary>Null for one whom nobody has met.</summary>
        public Member Member { get; }

        public Standing Standing { get; }

        public bool IsInParty => Standing <= Standing.IsIn;
    }

    /// <summary>
    /// Who is in the party and who leads it. The commands of the dialogs change that, as they alone bring somebody into
    /// the level too, and out of it.
    /// </summary>
    internal sealed class PeopleChanges
    {
        private const string JOIN = "add_npc_to_party", LEAVE = "remove_npc_from_party", LEAD = "set_party_leader";

        // The word by which whoever leaves goes out of the level.
        private const string GOES_OUT = "1";

        // A record that has it is of somebody who can be in a level.
        private const string CLASS = "classname";

        private readonly PlayedStory play;
        private readonly GameRecord[] characters;

        public PeopleChanges(PlayedStory play)
        {
            this.play = play;
            characters = play.Records.All.Where(one => one.Kind == RecordKind.Npc && one.Text(CLASS).Length > 0).ToArray();
        }

        /// <summary>Why the party cannot change now; null when it can.</summary>
        public string WhyFixed => play.IsWalking
            ? null : "The party can change only while you walk, not in a conversation, a scene or a battle.";

        /// <summary>
        /// The game's characters: those in the party in its order, then the others in that of the data. Nobody is met
        /// by this.
        /// </summary>
        public IReadOnlyList<Person> All()
        {
            Party party = play.Party;
            return party.Members.Select(one => play.Records.Find(one.Name)).Where(record => record != null)
                .Concat(characters.Where(record => !party.Has(record.Name)))
                .Select(record => new Person(record, party.Find(record.Name), StandingOf(record.Name))).ToArray();
        }

        public string Join(string name)
        {
            if (WhyFixed is string reason)
            {
                return reason;
            }

            if (StandingOf(name) == Standing.Waits)
            {
                return $"{name} is in another party of this level.";
            }

            if (play.Party.Members.Count >= Party.MOST)
            {
                return $"The party is full with {Party.MOST}. Take somebody out first.";
            }

            play.Commands.Run(new ToolCall(JOIN, name));
            return play.Party.Has(name) ? null : $"{name} could not join.";
        }

        /// <summary>Takes somebody out of the party and out of the level. The record stays.</summary>
        public string Leave(string name)
        {
            if (WhyFixed is string reason)
            {
                return reason;
            }

            if (play.Party.Members.Count <= 1)
            {
                return "The party needs somebody to lead it.";
            }

            play.Commands.Run(new ToolCall(LEAVE, name, GOES_OUT));
            return play.Party.Has(name) ? $"{name} could not leave." : null;
        }

        public string Lead(string name)
        {
            if (WhyFixed is string reason)
            {
                return reason;
            }

            play.Commands.Run(new ToolCall(LEAD, name));
            return StandingOf(name) == Standing.Leads ? null : $"{name} could not take the lead.";
        }

        private Standing StandingOf(string name)
        {
            Party party = play.Party;
            return PlayedStory.IsSame(party.Leader?.Name, name) ? Standing.Leads
                : party.Has(name) ? Standing.IsIn
                : party.Waiting.Any(one => one.Members.Any(other => PlayedStory.IsSame(other, name))) ? Standing.Waits
                : party.Find(name) != null ? Standing.IsOut : Standing.Unmet;
        }
    }
}
