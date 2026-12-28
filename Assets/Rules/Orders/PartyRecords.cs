using System;
using System.Collections.Generic;
using System.Linq;
using Overdue.Levels;
using Overdue.Parties;
using Overdue.Stories;

namespace Overdue.Orders
{
    /// <summary>
    /// The records of the parties, the one that is played and those that wait. Nothing here is about the level, except
    /// that whoever leaves is noted to have stood where his entity stands.
    /// </summary>
    internal sealed class PartyRecords
    {
        /// <summary>The one that there always is.</summary>
        public const int FIRST = 0;

        private const int LAST = 7;

        private readonly Party party;
        private readonly IMembers members;
        private readonly Characters characters;

        /// <param name="characters">Null for a story without a level, in which nobody stands anywhere.</param>
        public PartyRecords(Party party, IMembers members, Characters characters)
        {
            this.party = party;
            this.members = members;
            this.characters = characters;
        }

        public static bool IsSame(string one, string other) =>
            string.Equals(one, other, StringComparison.OrdinalIgnoreCase);

        public static bool IsNumber(int number) => number >= FIRST && number <= LAST;

        /// <summary>The party of a number that waits and has people; null for none.</summary>
        public WaitingParty Waiting(int number) =>
            party.Waiting.FirstOrDefault(one => one.Number == number && one.Members.Count > 0);

        /// <summary>Who leads a party that waits and has people.</summary>
        public static string LeaderOf(WaitingParty waiting) =>
            waiting.Members.FirstOrDefault(name => IsSame(name, waiting.Leader)) ?? waiting.Members[0];

        /// <summary>
        /// Puts a party among those that wait, by its number, in place of the one that had the number.
        /// </summary>
        public void PutWaiting(WaitingParty next)
        {
            Forget(next.Number);
            int index = 0;
            while (index < party.Waiting.Count && party.Waiting[index].Number < next.Number)
            {
                index++;
            }

            party.Waiting.Insert(index, next);
        }

        /// <summary>
        /// Another party is played, with the people who waited in it, if there are any; the one played until now waits.
        /// </summary>
        /// <param name="leader">The entity that leads the one played until now; null for none.</param>
        public void GoOver(int number, Entity leader)
        {
            WaitingParty next = Waiting(number);
            Forget(number);
            if (party.Members.Count > 0)
            {
                PutWaiting(Described(party.Number, party.Members.Select(one => one.Name), party.Leader?.Name, leader));
                LeaveAll();
            }

            party.Number = number;
            if (next != null)
            {
                JoinAll(next.Members, LeaderOf(next));
            }
        }

        /// <summary>The record of a party that waits.</summary>
        /// <param name="leader">Which of them leads it.</param>
        /// <param name="his">The entity of that one; null for none.</param>
        public static WaitingParty Described(int number, IEnumerable<string> names, string leader, Entity his)
        {
            var made = new WaitingParty(number) { Leader = leader, Place = his?.Place, Yaw = his?.Angles.Y ?? 0f };
            foreach (string name in names)
            {
                made.Members.Add(name);
            }

            return made;
        }

        public void LeaveAll()
        {
            foreach (string name in party.Members.Select(one => one.Name).ToArray())
            {
                Leave(name);
            }
        }

        public void Leave(string name)
        {
            NotePlace(name);
            members.Leave(party, name);
        }

        /// <summary>People come into a party that has nobody.</summary>
        /// <param name="leader">Whoever leads; the first when he could not join.</param>
        public void JoinAll(IEnumerable<string> names, string leader)
        {
            foreach (string name in names)
            {
                members.Join(party, name);
            }

            if (party.Has(leader))
            {
                members.Lead(party, leader);
            }
        }

        /// <summary>Writes into somebody's record where he stands, if he is in the level.</summary>
        public void NotePlace(string name)
        {
            Member record = party.Find(name);
            Entity his = characters?.Of(name);
            if (record != null && his != null)
            {
                record.Place = his.Place;
            }
        }

        /// <summary>There is only the first party again, as after each level, and nobody waits any more.</summary>
        /// <param name="numbers">Those of the same story. They change only if another party was played.</param>
        public void EndSplit(PartyNumbers numbers)
        {
            foreach (string name in party.Members.Select(one => one.Name)
                .Concat(party.Waiting.SelectMany(one => one.Members)).ToArray())
            {
                NotePlace(name);
            }

            if (party.Number != FIRST)
            {
                GoOver(FIRST, null);
                numbers.Clear();
            }

            party.Waiting.Clear();
        }

        private void Forget(int number)
        {
            for (int index = party.Waiting.Count - 1; index >= 0; index--)
            {
                if (party.Waiting[index].Number == number)
                {
                    party.Waiting.RemoveAt(index);
                }
            }
        }
    }
}
