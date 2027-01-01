using System.Collections.Generic;
using System.Linq;
using Overdue.Holding;
using Overdue.Levels;
using Overdue.Parties;
using Overdue.Stories;

namespace Overdue.Orders
{
    /// <summary>
    /// The party that the player walks: who joins and leaves it and who leads, in the records and in the level. An
    /// entity that somebody does not have is passed over, so that in a level that is only looked at the records alone
    /// change.
    /// </summary>
    internal sealed class PlayedParty
    {
        private readonly Level level;
        private readonly Party party;
        private readonly IMembers members;
        private readonly Holds holds;
        private readonly Characters characters;
        private readonly PartyRecords records;
        private readonly WalkingBehind walking;
        private readonly PartyNumbers numbers;

        public PlayedParty(
            Level level, Party party, IMembers members, Holds holds, Characters characters, PartyRecords records,
            WalkingBehind walking, PartyNumbers numbers)
        {
            this.level = level;
            this.party = party;
            this.members = members;
            this.holds = holds;
            this.characters = characters;
            this.records = records;
            this.walking = walking;
            this.numbers = numbers;
        }

        public bool IsFull => party.Members.Count >= Party.MOST;

        public bool Has(string name) => party.Has(name);

        /// <summary>Somebody joins, behind those who follow already. Nothing happens when he cannot.</summary>
        public void Join(string name)
        {
            if (TryJoin(name))
            {
                numbers.Write();
            }
        }

        /// <summary>
        /// Somebody leaves and stands where he is, and the others move up. They do so also when he is not in the party.
        /// One who was made only now, and did not lead, goes out of the level again: a dialog has somebody join and leave
        /// at once only to have him in the story. In the game he is left at the map's zero point, as a new one is there
        /// until he takes his place behind the leader with the next tick, and not beside the leader, where ours is made.
        /// </summary>
        /// <param name="goesOut">Whether his entity goes out of the level, if he was in the party.</param>
        public void Leave(string name, bool goesOut)
        {
            bool wasIn = party.Has(name);
            bool hasLed = IsLeading(name);
            Entity who = wasIn ? characters.Of(name) : null;
            if (wasIn)
            {
                records.Leave(name);
            }

            if (hasLed && party.Members.Count > 0)
            {
                string first = party.Members[0].Name;
                members.Lead(party, first);
                PassLead(characters.Give(first), InOrder());
            }
            else if (level.Leader != null)
            {
                walking.LineUp(level.Leader, InOrder());
            }

            if (wasIn)
            {
                End(who, goesOut || (!hasLed && characters.IsMadeNow(who)));
                numbers.Write();
            }
        }

        /// <summary>Somebody takes the lead from where he stands. One who is not in the party joins first.</summary>
        public void Lead(string name)
        {
            if (IsLeading(name) || (!party.Has(name) && !TryJoin(name)))
            {
                return;
            }

            // Who joins an empty party leads it by that.
            if (!IsLeading(name))
            {
                Entity next = characters.Give(name);
                members.Lead(party, name);
                PassLead(next, InOrder());
                Show();
            }

            numbers.Write();
        }

        /// <summary>The one who joined after the leader takes his place, and the others follow in their turn.</summary>
        public void LeadNext()
        {
            if (party.Members.Count <= 1)
            {
                return;
            }

            members.LeadNext(party);
            Entity last = level.Leader;
            Entity next = characters.Give(party.Leader.Name);
            if (last != null && next != null)
            {
                next.PutAt(last.Place, last.Angles);
            }

            PassLead(next, InTurn());
            Show();
            numbers.Write();
        }

        /// <summary>
        /// Somebody leads whom the player did not walk until now: he is free, whatever a dialog did with the last one.
        /// </summary>
        /// <param name="next">Null for one who has no entity.</param>
        public void TakeLead(Entity next)
        {
            if (next != null)
            {
                holds.LetGo(Holder.Talk, Things.Leader);
                walking.Free(next);
            }
        }

        /// <summary>Has the level show who leads and who the others are, as the records say it.</summary>
        public void Show()
        {
            level.Leader = EntityAt(0);
            for (int index = 0; index < level.Companions.Count; index++)
            {
                level.Companions[index] = EntityAt(index + 1);
            }
        }

        /// <summary>Those of the others who are in the level, in the order in which they joined.</summary>
        public IReadOnlyList<Entity> InOrder() => EntitiesOf(party.Members);

        // The same, beginning with the one who joined after the leader, and round to the first.
        private IReadOnlyList<Entity> InTurn()
        {
            int leads = party.Members.IndexOf(party.Leader);
            return EntitiesOf(party.Members.Skip(leads + 1).Concat(party.Members.Take(leads)));
        }

        private IReadOnlyList<Entity> EntitiesOf(IEnumerable<Member> people) =>
            people.Where(one => one != party.Leader).Select(one => characters.Of(one.Name))
                .Where(one => one != null).ToList();

        private Entity EntityAt(int place) => party.At(place) is Member member ? characters.Of(member.Name) : null;

        private bool IsLeading(string name) => party.Leader != null && PartyRecords.IsSame(party.Leader.Name, name);

        private bool TryJoin(string name)
        {
            bool wasEmpty = party.Members.Count == 0;
            if (party.Has(name) || !members.Join(party, name))
            {
                return false;
            }

            Entity who = characters.Give(name);
            if (wasEmpty)
            {
                TakeLead(who);
            }
            else if (who != null && level.Leader != null)
            {
                walking.Begin(who, level.Leader, InOrder().Count);
            }

            Show();
            return true;
        }

        // The level still shows the last leader, who may have left the party just now.
        private void PassLead(Entity next, IReadOnlyList<Entity> others)
        {
            if (next == null)
            {
                return;
            }

            holds.LetGo(Holder.Talk, Things.Leader);
            if (level.Leader != null)
            {
                walking.PassLead(level.Leader, next, others);
            }
            else
            {
                walking.Free(next);
                walking.LineUp(next, others);
            }
        }

        // He is stopped only now, after the others were told: so the way behind the leader stays.
        private void End(Entity who, bool goesOut)
        {
            if (who != null)
            {
                walking.Free(who);
            }

            Show();
            if (who != null && goesOut)
            {
                level.Remove(who);
            }
        }
    }
}
