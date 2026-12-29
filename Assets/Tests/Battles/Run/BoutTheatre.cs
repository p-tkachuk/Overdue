using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Overdue.Cutscenes;
using Overdue.Leading;
using Overdue.Levels;
using Overdue.Maps;
using Overdue.Movers;
using Overdue.Parties;
using Overdue.Scenes;
using Overdue.Showing;
using Overdue.Sounds;
using Overdue.Stories;

namespace Overdue.Tests
{
    /// <summary>
    /// Stands in for the scenes, the rules of the party and the records, and writes down what is asked of them.
    /// </summary>
    internal sealed class BoutTheatre : IScenes, IMembers, IGameRecords
    {
        private readonly List<string> diary;

        public BoutTheatre(List<string> diary) => this.diary = diary;

        /// <summary>The last scene that was asked for.</summary>
        public SceneOrder Last { get; private set; }

        /// <summary>Whether a scene is over as soon as it is asked for.</summary>
        public bool IsOverAtOnce { get; set; }

        /// <summary>The names of those who cannot join.</summary>
        public HashSet<string> Refused { get; } = new HashSet<string>();

        public Dictionary<string, GameRecord> Known { get; } =
            new Dictionary<string, GameRecord>(StringComparer.OrdinalIgnoreCase);

        public IScene Play(SceneOrder order)
        {
            Last = order;
            order.Source.Words.TryGetValue("classname", out string over);
            diary.Add($"scene {order.Script} over {over}");
            if (IsOverAtOnce)
            {
                order.Then();
            }

            return null;
        }

        public void Leave(Party party, string name)
        {
            diary.Add("leaves " + name);
            Member one = party.Find(name);
            party.Members.Remove(one);
            party.Others.Add(one);
            if (party.Leader == one)
            {
                party.Leader = party.Members.FirstOrDefault();
            }
        }

        public bool Join(Party party, string name)
        {
            diary.Add("joins " + name);
            if (Refused.Contains(name))
            {
                return false;
            }

            Member one = party.Find(name) ?? new Member(name) { Health = 50f };
            party.Others.Remove(one);
            party.Members.Add(one);
            return true;
        }

        public void Gain(Member member, int experience)
        {
            diary.Add($"gains {member.Name} {experience}");
            member.Experience += experience;
        }

        public GameRecord Find(string name) =>
            name != null && Known.TryGetValue(name, out GameRecord record) ? record : null;

        // Nobody asks for the rest.
        public Action<ICutscene, string> Beginning { get; set; }

        public Action GlidingBack { get; set; }

        public ISceneFight Fight { get; set; }

        public bool CanSkip => throw new NotSupportedException();

        public IReadOnlyCollection<GameRecord> All => throw new NotSupportedException();

        public void BeginStory() => throw new NotSupportedException();

        public void Enter(Level level, IMoversRun movers, ILeaderViewRun view) => throw new NotSupportedException();

        public void Leave() => throw new NotSupportedException();

        public void StopAll() => throw new NotSupportedException();

        public void Tick() => throw new NotSupportedException();

        public void Frame() => throw new NotSupportedException();

        public void Show(Shown shown) => throw new NotSupportedException();

        public void Skip() => throw new NotSupportedException();

        public Member Meet(Party party, string name) => throw new NotSupportedException();

        public bool Lead(Party party, string name) => throw new NotSupportedException();

        public void LeadNext(Party party) => throw new NotSupportedException();

        public int ExperienceAt(float level) => throw new NotSupportedException();

        public int LevelAt(int experience) => throw new NotSupportedException();

        public Attributes AttributesAt(string name, int level) => throw new NotSupportedException();

        public void SetLevel(Member member, int level) => throw new NotSupportedException();

        public void RaiseAll(Party party, float level) => throw new NotSupportedException();

        public void WorkOut(Member member) => throw new NotSupportedException();

        public void Limit(Party party) => throw new NotSupportedException();

        public BattleFigures Figures(
            Attributes attributes, int bodyBonus, int mindBonus, IEnumerable<Effect> effects) =>
            throw new NotSupportedException();

        public bool Learn(Party party, string skill) => throw new NotSupportedException();

        public void Forget(Party party, string skill) => throw new NotSupportedException();
    }

    /// <summary>One of the two places for music.</summary>
    internal sealed class BoutMusic : IMusic
    {
        private readonly List<string> diary;
        private readonly string whose;

        public BoutMusic(List<string> diary, string whose)
        {
            this.diary = diary;
            this.whose = whose;
        }

        public void Play(string name, float volume = 1f, bool isLooped = true) =>
            diary.Add($"{whose} plays {name}{(isLooped ? " again and again" : string.Empty)}");

        public void End(float? seconds = null) =>
            diary.Add(whose + (seconds == null ? " ends" : seconds == 0f ? " ends at once" : $" ends in {seconds}"));

        public void Pause() => diary.Add(whose + " pauses");

        public void Resume() => diary.Add(whose + " goes on");

        // Nobody asks for the rest.
        public bool IsPaused => throw new NotSupportedException();

        public int Pauses => throw new NotSupportedException();

        public void Enter(Level level) => throw new NotSupportedException();

        public void Leave() => throw new NotSupportedException();

        public void Frame(Halt halt) => throw new NotSupportedException();
    }

    /// <summary>A map that has nothing but a name.</summary>
    internal sealed class BoutMap : IMap
    {
        public BoutMap(string name) => Name = name;

        public string Name { get; }

        public IReadOnlyList<IReadOnlyDictionary<string, string>> Things => throw new NotSupportedException();

        public string ThingsText => throw new NotSupportedException();

        public IReadOnlyList<Maps.Body> Bodies => throw new NotSupportedException();

        public IReadOnlyList<Face> Faces => throw new NotSupportedException();

        public IReadOnlyList<FogBody> Fogs => throw new NotSupportedException();

        public ILightmaps Light() => throw new NotSupportedException();

        public ISight Sight() => throw new NotSupportedException();

        public Vector3 LightAt(Vector3 place, Lights lights) => throw new NotSupportedException();
    }
}
