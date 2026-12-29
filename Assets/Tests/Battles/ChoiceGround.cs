using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Overdue.Battles;
using Overdue.Parties;
using Overdue.Pictures;
using Overdue.Showing;

namespace Overdue.Tests
{
    /// <summary>
    /// Stands in for the ground of a battle, for what is of use to whom, for the view, and for what is heard.
    /// </summary>
    internal sealed class ChoiceGround : IField, IFighterEffects, IBattleView, IMachine
    {
        /// <summary>From where to where it is not clear, such as "1-4". It is everywhere else.</summary>
        public HashSet<string> Blocked { get; } = new HashSet<string>();

        /// <summary>From where to where nobody can strike. He can everywhere else.</summary>
        public HashSet<string> Far { get; } = new HashSet<string>();

        /// <summary>What is of no use to whom, such as "Salve Vex". All else is.</summary>
        public HashSet<string> Useless { get; } = new HashSet<string>();

        /// <summary>What the view was asked. The same twice in a row is there once.</summary>
        public List<string> Views { get; } = new List<string>();

        public List<string> Sounds { get; } = new List<string>();

        public bool IsClear(Battle battle, Spot from, Spot to, Fighter through = null) =>
            !Blocked.Contains(Way(from, to));

        public bool CanStrike(Spot from, Spot to) => !Far.Contains(Way(from, to));

        public bool IsOfUse(Fighter on, GameRecord thing) => !Useless.Contains($"{thing.Name} {on.Member.Name}");

        public void LookFrom(Spot spot) => See($"from {spot.Block.Number}");

        public void LookAt(Spot spot, bool isHit = false) =>
            See($"at {spot.Block.Number}{(isHit ? " hit" : string.Empty)}");

        public void LetGo() => See("let go");

        public void Play(SoundCue cue)
        {
            string name = cue.Name.Replace("ui/gen/ui_gen_", string.Empty).Replace(".wav", string.Empty);
            bool isUsual = cue.Volume == 1f && cue.Kind == SoundKind.Interface && cue.Place == null && !cue.IsLooped;
            Sounds.Add(isUsual ? name : $"{name} in another way");
        }

        public void Lay(Battle battle) => throw new NotSupportedException();

        public IReadOnlyList<Spot> PathTo(Battle battle, Spot from, Spot to) => throw new NotSupportedException();

        public bool CanShoot(Battle battle, Spot from, Spot to) => throw new NotSupportedException();

        public Reach ReachOf(IReadOnlyList<Effect> effects) => throw new NotSupportedException();

        public IReadOnlyList<Fighter> ReachedBy(Battle battle, Reach reach, Spot around, bool isTurned = false) =>
            throw new NotSupportedException();

        public IReadOnlyList<Effect> Put(Fighter on, IReadOnlyList<Effect> effects, bool lasts) =>
            throw new NotSupportedException();

        public void TakeOff(Fighter from, string effect) => throw new NotSupportedException();

        public float HarmOf(IReadOnlyList<Effect> effects) => throw new NotSupportedException();

        public void Begin(Battle battle, Surprise surprise) => throw new NotSupportedException();

        public void Join(Battle battle, Fighter newcomer) => throw new NotSupportedException();

        public void LimitBouge(Battle battle) => throw new NotSupportedException();

        public void Advance(Battle battle, float seconds, IList<EffectTick> ticks) =>
            throw new NotSupportedException();

        public void MakeReady(Fighter fighter) => throw new NotSupportedException();

        public void GoAgain(Fighter fighter) => throw new NotSupportedException();

        public void Begin(Battle battle, in Eye from) => throw new NotSupportedException();

        public void AwaitGlide() => throw new NotSupportedException();

        public void Frame(float seconds) => throw new NotSupportedException();

        public void KeepWithin(float yaw, float width) => throw new NotSupportedException();

        public void Move(Vector3 way) => throw new NotSupportedException();

        public void End() => throw new NotSupportedException();

        public void Hush(Levels.Entity source) => throw new NotSupportedException();

        public void MovePointer(Vector2 place) => throw new NotSupportedException();

        public void Photograph(int width, int height, Action<Picture> taken) => throw new NotSupportedException();

        public void Quit() => throw new NotSupportedException();

        private static string Way(Spot from, Spot to) => $"{from.Block.Number}-{to.Block.Number}";

        private void See(string what)
        {
            if (Views.LastOrDefault() != what)
            {
                Views.Add(what);
            }
        }
    }
}
