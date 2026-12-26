using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Overdue.Levels;
using Overdue.Stories;

namespace Overdue.Orders
{
    /// <summary>The parties of a level where there are several, of which the player walks one.</summary>
    internal sealed class SplitParties
    {
        private readonly Level level;
        private readonly Party party;
        private readonly Characters characters;
        private readonly PartyRecords records;
        private readonly PlayedParty played;
        private readonly WalkingBehind walking;
        private readonly PartyNumbers numbers;

        public SplitParties(
            Level level, Party party, Characters characters, PartyRecords records, PlayedParty played,
            WalkingBehind walking, PartyNumbers numbers)
        {
            this.level = level;
            this.party = party;
            this.characters = characters;
            this.records = records;
            this.played = played;
            this.walking = walking;
            this.numbers = numbers;
        }

        /// <summary>Whether a new party can have the number: no other one has it, played or waiting.</summary>
        public bool IsFree(int number) =>
            PartyRecords.IsNumber(number) && number != party.Number && records.Waiting(number) == null;

        /// <summary>The player walks another party from now on. The people of the last one stay as they are.</summary>
        /// <returns>False when that is refused. Then nothing has changed.</returns>
        public bool TryGoOver(int number)
        {
            if (number == party.Number)
            {
                return true;
            }

            bool hasPeople = number == PartyRecords.FIRST || records.Waiting(number) != null;
            if (!PartyRecords.IsNumber(number) || !hasPeople || party.Members.Count == 0)
            {
                return false;
            }

            Entity last = level.Leader;
            records.GoOver(number, last);
            if (last != null)
            {
                last.Velocity = Vector3.Zero;
                last.Stops = Stops.Nothing;
            }

            if (party.Leader != null)
            {
                played.TakeLead(characters.Give(party.Leader.Name));
            }

            played.Show();
            numbers.Clear();
            return true;
        }

        /// <summary>Makes a party that waits. The first leads it.</summary>
        /// <param name="names">Those of records, each once, at least one.</param>
        public void Create(int number, IReadOnlyList<string> names) => PutWaiting(number, names, null);

        /// <summary>
        /// A party has these people from now on and no others, whether it is played, waits or is new.
        /// </summary>
        /// <param name="names">Those of records, each once, at least one.</param>
        public void SetPeople(int number, IReadOnlyList<string> names)
        {
            if (number == party.Number)
            {
                SetPlayed(names);
                return;
            }

            Vector3? place = null;
            if (records.Waiting(number) is WaitingParty before)
            {
                place = characters.Of(PartyRecords.LeaderOf(before))?.Place;
                Dismiss(before.Members);
            }

            PutWaiting(number, names, place);
        }

        /// <summary>Puts all of a party at a point. Nothing happens for one without people.</summary>
        public void Move(int number, Vector3 point)
        {
            Entity leader;
            IReadOnlyList<Entity> others;
            if (number == party.Number && party.Members.Count > 0)
            {
                leader = level.Leader;
                others = played.InOrder();
            }
            else if (records.Waiting(number) is WaitingParty waiting)
            {
                waiting.Place = point;
                leader = characters.Of(PartyRecords.LeaderOf(waiting));
                others = OthersOf(waiting);
            }
            else
            {
                return;
            }

            foreach (Entity one in others.Prepend(leader).Where(one => one != null))
            {
                one.PutAt(point, one.Angles);
            }

            if (leader != null)
            {
                walking.LineUpAnew(leader, others);
            }
        }

        /// <summary>Those behind the leader of a party that waits, in their order, who are in the level.</summary>
        public IReadOnlyList<Entity> OthersOf(WaitingParty waiting)
        {
            string leader = PartyRecords.LeaderOf(waiting);
            return waiting.Members.Where(name => !PartyRecords.IsSame(name, leader))
                .Select(name => characters.Of(name)).Where(one => one != null).ToList();
        }

        private void SetPlayed(IReadOnlyList<string> names)
        {
            string hasLed = party.Leader?.Name;
            Vector3? place = hasLed != null ? level.Leader?.Place : null;
            string[] before = party.Members.Select(one => one.Name).ToArray();
            records.LeaveAll();
            Dismiss(before);
            records.JoinAll(names, names[0]);

            // Whoever is made now stands where the last leader stands, whom the level still has.
            Entity first = Bring(names, place, out List<Entity> others);
            if (!PartyRecords.IsSame(names[0], hasLed))
            {
                played.TakeLead(first);
            }

            if (first != null)
            {
                walking.LineUpAnew(first, others);
            }

            played.Show();
            numbers.Write();
        }

        private void PutWaiting(int number, IReadOnlyList<string> names, Vector3? place)
        {
            Entity first = Bring(names, place, out List<Entity> others);
            if (first != null)
            {
                walking.FreeToWait(first);
                walking.LineUpAnew(first, others);
            }

            records.PutWaiting(PartyRecords.Described(number, names, names[0], first));
            numbers.Clear();
        }

        // Each gets his entity. The first is put at a place, if there is one, and keeps his own angles.
        private Entity Bring(IReadOnlyList<string> names, Vector3? place, out List<Entity> others)
        {
            Entity first = characters.Give(names[0]);
            others = names.Skip(1).Select(name => characters.Give(name)).Where(one => one != null).ToList();
            if (first != null && place != null)
            {
                first.PutAt(place.Value, first.Angles);
            }

            return first;
        }

        // They are nobody's people any more and stand where they are.
        private void Dismiss(IEnumerable<string> names)
        {
            foreach (string name in names)
            {
                records.NotePlace(name);
                if (characters.Of(name) is Entity who)
                {
                    walking.Free(who);
                }
            }
        }
    }
}
