using System;
using System.Collections.Generic;
using System.Linq;
using Overdue.Battles;
using Overdue.Dialogs;
using Overdue.Stories;

namespace Overdue.Tests
{
    /// <summary>
    /// Stands in for the deeds and the spells. What is asked is written down, and is over when a test says so: by the
    /// names in the diary, such as "Vex Attack Gnaw", "Gnaw Beat" and "fall Nib".
    /// </summary>
    internal sealed class TurnDoings : IDeeds, IBattleSpells
    {
        private readonly List<string> diary;
        private readonly List<(string Name, Action Then)> open = new List<(string, Action)>();

        public TurnDoings(List<string> diary) => this.diary = diary;

        /// <summary>The names of those that are over before they return.</summary>
        public HashSet<string> AtOnce { get; } = new HashSet<string>();

        /// <summary>What comes with a name, before it is over at once; null for nothing.</summary>
        public Action<string> Doing { get; set; }

        /// <summary>What goes on, in the order in which it has begun.</summary>
        public string Open => string.Join(", ", open.Select(one => one.Name));

        public static string NameOf(Turn turn)
        {
            string to = turn.At != null ? " " + turn.At.Record.Name : turn.To != null ? " " + turn.To.Block.Number : "";
            return $"{turn.Who.Record.Name} {turn.Deed}{to}";
        }

        /// <summary>The first of this name is over.</summary>
        public void End(string name)
        {
            int at = open.FindIndex(one => one.Name == name);
            Action then = open[at].Then;
            open.RemoveAt(at);
            then();
        }

        public void Do(Turn turn, Action then) => Begin(NameOf(turn), then);

        public void Do(Fighter who, Move move, Action then) => Begin($"{who.Record.Name} {move.Kind}", then);

        public void Fall(Fighter who, Action then) => Begin("fall " + who.Record.Name, then);

        public void Cast(Turn turn, Action then) => Begin("cast " + NameOf(turn), then);

        public void Show(EffectTick tick, Action then) =>
            Begin($"show {tick.On.Record.Name} {tick.Effect} {tick.Damage}", then);

        public void Reveal(Fighter who) => diary.Add("reveal " + who.Record.Name);

        public void Hide(Fighter who) => diary.Add("hide " + who.Record.Name);

        void IDeeds.Tick() => diary.Add("tick deeds");

        void IBattleSpells.Tick() => diary.Add("tick spells");

        void IDeeds.Begin(Story story, Battle battle, ICourse course, IDialogsRun dialogs) =>
            throw new NotSupportedException("The running battle does that.");

        void IBattleSpells.Begin(Story story, Battle battle, ICourse course) =>
            throw new NotSupportedException("The running battle does that.");

        public void Bring(Fighter who, string script, Action then) =>
            throw new NotSupportedException("The running battle does that.");

        void IDeeds.Stop() => throw new NotSupportedException("The running battle does that.");

        void IBattleSpells.Stop() => throw new NotSupportedException("The running battle does that.");

        void IDeeds.End() => throw new NotSupportedException("The running battle does that.");

        private void Begin(string name, Action then)
        {
            diary.Add(name);
            Doing?.Invoke(name);
            if (AtOnce.Contains(name))
            {
                then();
            }
            else
            {
                open.Add((name, then));
            }
        }
    }
}
