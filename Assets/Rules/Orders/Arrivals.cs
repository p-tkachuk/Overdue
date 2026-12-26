using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Overdue.Levels;
using Overdue.Stories;

namespace Overdue.Orders
{
    /// <summary>Brings the people of the story into a level as it is entered.</summary>
    internal sealed class Arrivals
    {
        private const string START = "info_party_start";
        private const string WHOSE = "target";

        private readonly Level level;
        private readonly Party party;
        private readonly Characters characters;
        private readonly PlayedParty played;
        private readonly SplitParties split;
        private readonly WalkingBehind walking;

        public Arrivals(
            Level level, Party party, Characters characters, PlayedParty played, SplitParties split,
            WalkingBehind walking)
        {
            this.level = level;
            this.party = party;
            this.characters = characters;
            this.played = played;
            this.split = split;
            this.walking = walking;
        }

        /// <summary>
        /// Everybody has his entity, and whoever follows stands in his place at once: a dialog can take somebody out of
        /// the party in the first moment, and he has to stand near the leader then.
        /// </summary>
        public void Enter(bool isNew)
        {
            if (isNew)
            {
                PutAtStarts();
                BringNew();
            }
            else
            {
                FindLeader();
                FindAll();
            }

            var followers = new List<Entity>();
            if (party.Leader != null)
            {
                played.Show();
                LineUp(level.Leader, played.InOrder(), followers);
            }

            foreach (WaitingParty waiting in party.Waiting.Where(one => one.Members.Count > 0))
            {
                Entity leader = characters.Of(PartyRecords.LeaderOf(waiting));
                if (leader != null)
                {
                    // In a save he may follow the leader of the level, as it cannot tell.
                    walking.EndFollowing(leader);
                    leader.Stops = Stops.Nothing;
                    LineUp(leader, split.OthersOf(waiting), followers);
                }
            }

            walking.PutInPlace(followers);
        }

        private void LineUp(Entity leader, IReadOnlyList<Entity> others, List<Entity> followers)
        {
            if (leader != null)
            {
                walking.LineUpAnew(leader, others);
                followers.AddRange(others);
            }
        }

        // Whoever is not in the party waits where the map has a start for him, until he is needed.
        private void PutAtStarts()
        {
            foreach (Member one in party.Others)
            {
                Entity start = level.Entities.FirstOrDefault(
                    entity => entity.Says(EntityWords.CLASS, START) && entity.Says(WHOSE, one.Name));
                if (start == null)
                {
                    continue;
                }

                string sequence = start.Words.TryGetValue(EntityWords.SEQUENCE, out string his) ? his : "";
                if (characters.Make(one.Name, start.Place, start.Angles, sequence) != null)
                {
                    level.Remove(start);
                }
            }
        }

        // Whom the map itself has of their classes is somebody else.
        private void BringNew()
        {
            foreach (Member one in party.Members)
            {
                if (one == party.Leader)
                {
                    characters.Remember(one.Name, level.Leader);
                }
                else
                {
                    characters.Make(one.Name);
                }
            }
        }

        // A few saves have the player's entity as it was before the lead passed.
        private void FindLeader()
        {
            if (party.Leader == null)
            {
                return;
            }

            string name = party.Leader.Name;
            Entity there = level.Leader;
            if (Characters.IsOf(there, name))
            {
                characters.Remember(name, there);
            }
            else if (characters.Make(name, there.Place, there.Angles) is Entity made)
            {
                level.Remove(there);
                level.Leader = made;
            }
        }

        private void FindAll()
        {
            foreach (Member one in party.Members.Where(one => one != party.Leader))
            {
                Find(one.Name, level.Leader.Place, level.Leader.Angles);
            }

            Vector3 otherwise = level.Leader?.Place ?? Vector3.Zero;
            foreach (WaitingParty waiting in party.Waiting)
            {
                foreach (string name in waiting.Members)
                {
                    Find(name, waiting.Place ?? otherwise, new Vector3(0f, waiting.Yaw, 0f));
                }
            }
        }

        // Whoever is there stays where he stands. The place is for one who has to be made.
        private void Find(string name, Vector3 place, Vector3 angles)
        {
            Entity his = level.Companions.FirstOrDefault(one => one != null && Characters.IsOf(one, name))
                ?? characters.FirstOf(name);
            if (his == null)
            {
                characters.Make(name, place, angles);
            }
            else
            {
                characters.Remember(name, his);
            }
        }
    }
}
