using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Overdue.Collision;
using Overdue.Levels;
using Overdue.Maps;
using Overdue.Parties;
using Overdue.Settings;
using Overdue.Stories;
using Overdue.Walks;

namespace Overdue.Tests
{
    /// <summary>The rules of who is in the party. The game knows seven characters here.</summary>
    internal sealed class PartyMembers : IMembers
    {
        private static readonly string[] KNOWN = { "Boots", "Grumpos", "PAL", "Rho", "Democratus", "Stiletto", "Paco" };

        public Member Meet(Party party, string name)
        {
            string known = KNOWN.FirstOrDefault(one => one.Equals(name, StringComparison.OrdinalIgnoreCase));
            Member member = party.Find(name);
            if (member == null && known != null)
            {
                // It goes by who is in the party at that moment. Here only by how many.
                member = new Member(known) { Experience = party.Members.Count };
                party.Others.Add(member);
            }

            return member;
        }

        public bool Join(Party party, string name)
        {
            if (party.Has(name) || party.Members.Count >= Party.MOST || !(Meet(party, name) is Member member))
            {
                return party.Has(name);
            }

            party.Others.Remove(member);
            party.Members.Add(member);
            party.Leader ??= member;
            return true;
        }

        public void Leave(Party party, string name)
        {
            if (party.Has(name))
            {
                Member member = party.Find(name);
                party.Members.Remove(member);
                party.Others.Add(member);
                party.Leader = party.Leader == member ? party.Members.FirstOrDefault() : party.Leader;
            }
        }

        public bool Lead(Party party, string name)
        {
            bool canLead = Join(party, name);
            party.Leader = canLead ? party.Find(name) : party.Leader;
            return canLead;
        }

        public void LeadNext(Party party) => party.Leader = party.Members.Count == 0
            ? null : party.Members[(party.Members.IndexOf(party.Leader) + 1) % party.Members.Count];

        public int ExperienceAt(float level) => throw new NotSupportedException();

        public int LevelAt(int experience) => throw new NotSupportedException();

        public Attributes AttributesAt(string name, int level) => throw new NotSupportedException();

        public void SetLevel(Member member, int level) => throw new NotSupportedException();

        public void RaiseAll(Party party, float level) => throw new NotSupportedException();

        public void Gain(Member member, int experience) => throw new NotSupportedException();

        public void WorkOut(Member member) => throw new NotSupportedException();

        public void Limit(Party party) => throw new NotSupportedException();

        public BattleFigures Figures(
            Attributes attributes, int bodyBonus, int mindBonus, IEnumerable<Effect> effects) =>
            throw new NotSupportedException();

        public bool Learn(Party party, string skill) => throw new NotSupportedException();

        public void Forget(Party party, string skill) => throw new NotSupportedException();
    }

    /// <summary>There is one setting, "cam_fardist".</summary>
    internal sealed class PartySettings : ISettings
    {
        public float Farthest { get; set; } = 64f;

        public int Changes => 0;

        public string User => null;

        public void Add(string name, string start)
        {
        }

        public string Text(string name) => FormattableString.Invariant($"{Number(name)}");

        public float Number(string name) =>
            name.Equals("cam_fardist", StringComparison.OrdinalIgnoreCase) ? Farthest : 0f;

        public void Set(string name, string value) => throw new NotSupportedException();

        public void Set(string name, float value) => throw new NotSupportedException();

        public float Start(string setting) => throw new NotSupportedException();

        public bool TryRange(string setting, out float lowest, out float highest) => throw new NotSupportedException();

        public void Apply(SettingsFor use) => throw new NotSupportedException();

        public IReadOnlyList<string> Users() => throw new NotSupportedException();

        public bool IsUserName(string name) => throw new NotSupportedException();

        public void Load(string user) => throw new NotSupportedException();

        public void Save() => throw new NotSupportedException();
    }

    /// <summary>
    /// Makes people. A class that begins with "character_" is a member's, and has an entry of the dialogs of its own.
    /// </summary>
    internal sealed class PartyMakers : ILevels
    {
        public const string OWN_ENTRY = "5000:1";

        public static EntityKind KindOf(string name)
        {
            bool isMember = name.StartsWith("character_", StringComparison.OrdinalIgnoreCase);
            return new EntityKind(name, isMember ? Nature.Member : Nature.Character, sequence: OWN_ENTRY);
        }

        public Level Enter(IMap map, Arrival arrival) => throw new NotSupportedException();

        public Entity Make(
            Level level, IReadOnlyDictionary<string, string> words, Vector3 place, Vector3 angles, ISpace ground = null)
        {
            if (ground != null)
            {
                throw new NotSupportedException("Nobody of the party is put on the ground.");
            }

            var own = new Dictionary<string, string>(words, StringComparer.OrdinalIgnoreCase);
            own.TryAdd("sequence", OWN_ENTRY);
            Entity made = level.Add(own, KindOf(own["classname"]));
            made.PutAt(place, angles);
            made.Stops = Stops.Box;
            return made;
        }
    }

    /// <summary>
    /// Walks as the contract has them, but on a flat floor without walls: whoever follows is put in his place and stays
    /// there. The ways have numbers, so that a test sees whether one is a new one.
    /// </summary>
    internal sealed class PartyWalks : IWalksRun
    {
        private readonly Level level;
        private readonly Dictionary<Entity, Way> ways = new Dictionary<Entity, Way>();
        private readonly HashSet<Entity> toBePut = new HashSet<Entity>();
        private int laid;

        public PartyWalks(Level level) => this.level = level;

        /// <summary>The number of the way behind somebody, 0 for none.</summary>
        public int WayBehind(Entity whom) => ways.TryGetValue(whom, out Way way) ? way.Number : 0;

        public void Tick(Entity who)
        {
            Entity whom = who.Walk?.Follows;
            if (whom == null || who.Walk.IsKept || who.Walk.Errand != null || who.Walk.StandsUntil > level.Ticks)
            {
                return;
            }

            if (!ways.TryGetValue(whom, out Way way))
            {
                double turn = whom.Angles.Y * Math.PI / 180.0;
                way = new Way(++laid, new Vector3((float)Math.Cos(turn), (float)Math.Sin(turn), 0f));
                ways.Add(whom, way);
            }

            if (toBePut.Remove(who))
            {
                who.MoveTo(whom.Place - way.Direction * who.Walk.Distance, who.Angles);
            }
        }

        public void Follow(Entity who, Entity whom, float distance)
        {
            if (whom.Walk?.Follows == who)
            {
                if (ways.TryGetValue(who, out Way way))
                {
                    ways[whom] = new Way(way.Number, way.Direction);
                }

                End(whom);
            }

            if (who.Walk?.Follows != whom)
            {
                End(who);
            }

            who.Walk ??= new WalkState();
            who.Walk.Follows = whom;
            who.Walk.Distance = distance;
            who.Stops = Stops.Nothing;
            who.Take(Driver.Walk);
            toBePut.Add(who);
        }

        public void Stop(Entity who)
        {
            End(who);
            if (who.Walk != null)
            {
                who.Walk.Errand = null;
                who.Walk.StandsUntil = 0;
            }

            who.LetGo(Driver.Walk);
        }

        public void Push(Entity met, Entity by) => throw new NotSupportedException();

        public void Send(Entity who, Errand errand, bool isAtOnce = true) => throw new NotSupportedException();

        public bool SendAlong(Entity who, string corner) => throw new NotSupportedException();

        public void Stand(Entity who, float seconds, float? yaw = null) => throw new NotSupportedException();

        public bool Turn(Entity who, float yaw) => throw new NotSupportedException();

        private void End(Entity who)
        {
            Entity whom = who.Walk?.Follows;
            if (whom == null)
            {
                return;
            }

            who.Walk.Follows = null;
            who.Walk.Distance = 0f;
            who.Stops = Stops.Box;
            if (level.Entities.All(one => one.Walk?.Follows != whom))
            {
                ways.Remove(whom);
            }
        }

        private sealed class Way
        {
            public Way(int number, Vector3 direction)
            {
                Number = number;
                Direction = direction;
            }

            public int Number { get; }

            public Vector3 Direction { get; }
        }
    }
}
