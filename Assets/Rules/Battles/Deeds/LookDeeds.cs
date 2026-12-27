using System.Collections.Generic;
using System.Linq;
using Overdue.Files;
using Overdue.Parties;

namespace Overdue.Battles
{
    /// <summary>
    /// Carries out the battle skill by which somebody is looked at for a while. It is over by the clock, whatever its
    /// script does.
    /// </summary>
    internal sealed class LookDeeds
    {
        // The ticks after which the line of help says how he is, and after which it is over.
        private const int TICKS_TO_WORD = 120, TICKS_TO_END = 200;

        private const string WORD_TEXT = "Scanned", WORD_WITH_EFFECTS_TEXT = "ScannedWithEffects";

        // An effect that is told of too, though no blow brings it, and the text with its name.
        private const string STUNNED = "color_stun", STUNNED_TEXT = "ColorStunned";

        private readonly Battle battle;
        private readonly RunningDeeds deeds;
        private readonly IThings things;
        private readonly IFighterEffects effects;
        private readonly DeedScripts scripts;
        private readonly DeedEnd end;
        private readonly IGameTexts texts;
        private readonly List<Look> looks = new List<Look>();

        public LookDeeds(
            Battle battle, RunningDeeds deeds, IThings things, IFighterEffects effects, DeedScripts scripts,
            DeedEnd end, IGameTexts texts)
        {
            this.battle = battle;
            this.deeds = deeds;
            this.things = things;
            this.effects = effects;
            this.scripts = scripts;
            this.end = end;
            this.texts = texts;
        }

        public void Begin(RunningDeed deed, Turn turn)
        {
            effects.Put(turn.At, things.Effects(turn.Record.Text(DeedSkill.EFFECT)), lasts: false);
            looks.Add(new Look(deed, turn.At));
            scripts.PlayWithView(DeedSkill.ScriptAt(turn.At, turn.Record), (turn.Who.Body, turn.At.Body));
        }

        public void Tick()
        {
            foreach (Look look in looks.ToArray())
            {
                look.Ticks++;
                if (look.Ticks == TICKS_TO_WORD)
                {
                    battle.News.Enqueue(WordOf(look.At));
                }
                else if (look.Ticks == TICKS_TO_END)
                {
                    looks.Remove(look);
                    end.Close(look.Deed);
                }
            }
        }

        /// <summary>The battle is decided. Nothing more comes of it.</summary>
        public void Stop()
        {
            foreach (Look look in looks)
            {
                deeds.CallOff(look.Deed);
            }

            looks.Clear();
        }

        private string WordOf(Fighter at)
        {
            string name = at.Record.Name;
            int health = (int)at.Member.Health, most = (int)at.Member.MostHealth;
            string on = string.Concat(
                at.Effects.Select(one => one.Name).Where(IsTold).Select(one => NameOf(one) + " "));
            return on.Length == 0
                ? texts.Text(WORD_TEXT, name, health, most)
                : texts.Text(WORD_WITH_EFFECTS_TEXT, name, health, most, on);
        }

        private static bool IsTold(string effect) => effect == STUNNED || BlowStatuses.IsOne(effect);

        private string NameOf(string effect) => effect == STUNNED
            ? texts.Text(STUNNED_TEXT)
            : char.ToUpperInvariant(effect[0]) + effect.Substring(1);

        /// <summary>One look, and how long it goes on already.</summary>
        private sealed class Look
        {
            public Look(RunningDeed deed, Fighter at)
            {
                Deed = deed;
                At = at;
            }

            public RunningDeed Deed { get; }

            public Fighter At { get; }

            public int Ticks { get; set; }
        }
    }
}
