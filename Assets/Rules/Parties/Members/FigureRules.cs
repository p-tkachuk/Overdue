using System;
using System.Collections.Generic;
using Overdue.Stories;

namespace Overdue.Parties
{
    /// <summary>Works out what a battle goes by, from attributes and what is on somebody.</summary>
    internal static class FigureRules
    {
        private const double ALL = 100;

        public static BattleFigures WorkOut(
            Attributes attributes, int bodyBonus, int mindBonus, IEnumerable<Effect> effects)
        {
            // How much each figure has, in percent of what the attributes give.
            double beat = ALL, block = ALL, mysticBeat = ALL, mysticBlock = ALL, beefiness = ALL, speed = ALL;
            foreach (Effect effect in effects ?? Array.Empty<Effect>())
            {
                switch (effect.Name)
                {
                    case "remove_beat":
                        beat -= effect.Amount;
                        break;
                    case "add_block":
                        block += effect.Amount;
                        break;
                    case "remove_block":
                        block -= effect.Amount;
                        break;
                    case "remove_mysbeat":
                        mysticBeat -= effect.Amount;
                        break;
                    case "add_mysblock":
                        mysticBlock += effect.Amount;
                        break;
                    case "remove_mysblock":
                        mysticBlock -= effect.Amount;
                        break;
                    case "add_beefiness":
                        beefiness += effect.Amount;
                        break;
                    case "remove_beefiness":
                        beefiness -= effect.Amount;
                        break;
                    case "add_beatspeed":
                        speed += effect.Amount;
                        break;
                    case "remove_beatspeed":
                        speed -= effect.Amount;
                        break;
                }
            }

            // Of the means only that of the block keeps its half.
            return new BattleFigures(
                Part(Math.Truncate(Mean(attributes.Might, attributes.Agility)), beat),
                Part(Mean(attributes.Agility, attributes.Wisdom), block),
                Part((double)attributes.Wisdom + mindBonus, mysticBeat),
                Part(Math.Truncate(Mean(attributes.Wisdom, attributes.Might)) + mindBonus, mysticBlock),
                Part((double)attributes.Might + bodyBonus, beefiness),
                Part((double)attributes.Agility + bodyBonus, speed));
        }

        private static double Mean(double one, double other) => (one + other) / 2;

        // Who loses more than all of it has none.
        private static int Part(double figure, double percent) => (int)(figure * Math.Max(0, percent) / ALL);
    }
}
