using System;
using Overdue.Chance;
using Overdue.Parties;
using Overdue.Stories;

namespace Overdue.Battles
{
    /// <summary>What each effect does as it comes to somebody.</summary>
    internal sealed class EffectArrivals
    {
        // The gauge of one who has got his will back: he is as good as ready.
        private const float NEARLY_READY = 0.95f;

        // A dead one rises with his most health divided by this.
        private const float RISEN = 10f;

        // The seconds by which bane sets a gauge back.
        private const float BANED = 0.3f;
        private const int FIGURES = 6;

        private readonly FighterFigures figures;
        private readonly FighterFilling filling;
        private readonly EffectTimes times;
        private readonly Dice dice;

        public EffectArrivals(FighterFigures figures, FighterFilling filling, EffectTimes times, Dice dice)
        {
            this.figures = figures;
            this.filling = filling;
            this.times = times;
            this.dice = dice;
        }

        /// <summary>Lets an effect work on somebody.</summary>
        /// <param name="lasts">Whether it stays until it is taken off, if it is on him from now on.</param>
        /// <returns>Whether it counts as done.</returns>
        public bool Put(Fighter on, Effect effect, bool lasts)
        {
            if (EffectKinds.IsStatus(effect.Name))
            {
                PutStatus(on, effect, lasts);
                return true;
            }

            string cured = EffectKinds.CuredBy(effect.Name);
            if (cured != null)
            {
                // To thaw somebody helps against what lasts too.
                return on.Remove(cured, isOnlyPassing: cured != EffectNames.FREEZE);
            }

            Member member = on.Member;
            switch (effect.Name)
            {
                case EffectNames.ADD_HEALTH:
                    if (on.IsDead || member.Health >= member.MostHealth)
                    {
                        return false;
                    }

                    member.Health = Limited.Raise(member.Health, effect.Amount, member.MostHealth);
                    return true;
                case EffectNames.BOON:
                    if (!on.IsDead)
                    {
                        member.Health = Limited.Raise(member.Health, effect.Amount, member.MostHealth);
                    }

                    return true;
                case EffectNames.HARM:
                    if (!on.Has(EffectNames.INVULNERABLE))
                    {
                        member.Health = Limited.Lower(member.Health, effect.Amount);
                    }

                    return true;
                case EffectNames.ADD_NRG:
                    member.Nrg = Limited.Raise(member.Nrg, effect.Amount, member.MostNrg);
                    return true;
                case EffectNames.RESURRECT:
                    if (!on.IsDead)
                    {
                        return false;
                    }

                    member.Health = member.MostHealth / RISEN;
                    return true;
                case EffectNames.COLOR_STUN:
                    if (!on.Has(EffectNames.COLOR_STUN))
                    {
                        Add(on, effect, lasts);
                    }

                    return true;
                default:
                    if (!EffectKinds.IsForBlows(effect.Name))
                    {
                        Add(on, effect, lasts);
                    }

                    return true;
            }
        }

        private void PutStatus(Fighter on, Effect status, bool lasts)
        {
            if (on.Side == Side.Party && EffectKinds.TakesWill(status.Name) && GiveWillBack(on))
            {
                on.Gauge = NEARLY_READY;
                return;
            }

            if (EffectGuards.KeepOff(on, status.Name))
            {
                return;
            }

            bool wasOn = on.Has(status.Name);
            Add(on, status, lasts);
            if (status.Name == EffectNames.BANE)
            {
                filling.SetBack(on, BANED);
            }
            else if (status.Name == EffectNames.WINKY)
            {
                if (!wasOn)
                {
                    on.Gauge = 0f;
                }

                on.Effects.Add(SpoilFigure(on, lasts));
            }
        }

        // Whether he had lost it.
        private static bool GiveWillBack(Fighter to)
        {
            bool isThawed = to.Remove(EffectNames.FREEZE);
            bool isSane = to.Remove(EffectNames.NUTS);
            return to.Remove(EffectNames.PSYSLAVE) || isThawed || isSane;
        }

        // An effect with a time is there once, with the best of the old one and the new one.
        private void Add(Fighter on, Effect effect, bool lasts)
        {
            if (!EffectKinds.HasTime(effect.Name))
            {
                on.Effects.Add(new EffectOn(effect.Name, effect.Amount, lasts));
                return;
            }

            float amount = effect.Amount;
            for (int index = 0; index < on.Effects.Count; index++)
            {
                EffectOn old = on.Effects[index];
                if (old.Name == effect.Name)
                {
                    amount = Math.Max(amount, old.Amount);
                    lasts |= old.Lasts;
                }
            }

            on.Remove(effect.Name);
            var added = new EffectOn(effect.Name, amount, lasts);
            if (!lasts)
            {
                times.Start(added);
            }

            on.Effects.Add(added);
        }

        // Takes half of one of his figures, as chance says. It has no time, and is not given back with the winky.
        private EffectOn SpoilFigure(Fighter of, bool lasts)
        {
            BattleFigures now = figures.Of(of);
            (string effect, int figure) = dice.Below(FIGURES) switch
            {
                0 => ("remove_beat", now.Beat),
                1 => ("remove_block", now.Block),
                2 => ("remove_mysbeat", now.MysticBeat),
                3 => ("remove_mysblock", now.MysticBlock),
                4 => ("remove_beefiness", now.Beefiness),
                _ => ("remove_beatspeed", now.Speed),
            };
            return new EffectOn(effect, figure / 2, lasts);
        }
    }
}
