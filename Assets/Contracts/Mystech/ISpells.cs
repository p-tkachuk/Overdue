using System.Collections.Generic;
using Overdue.Parties;
using Overdue.Stories;

namespace Overdue.Mystech
{
    /// <summary>
    /// What MysTech devices do. Each row of a device is a spell, and this says which one, what it takes and gives, who
    /// can use it, and what a device is worth. Kept by the part MysTech; asked by Battles, by Screens for the bench,
    /// the page of a member and the best gear, and by the debug menu. It changes nothing: who pays for a spell and whom
    /// it hits is Battles' concern. A device is one that <c>IDevices.Look</c> gave. All calls come on one thread.
    /// </summary>
    public interface ISpells
    {
        /// <summary>The spell of a row.</summary>
        /// <param name="times">1, 2, 4 or 8: how many times the row is used at once.</param>
        /// <returns>Null for a row without a bug in its slots, for no device, and without the tables.</returns>
        Spell Look(Device device, int row, int times);

        /// <summary>
        /// The list from which a battle's player takes a row: a line for each row that has a bug in a slot.
        /// </summary>
        IReadOnlyList<SpellRow> Rows(Device device, Member user);

        /// <summary>
        /// The list from which the player then takes a power, the highest one first. Empty when the user's shield cell
        /// could not give enough for any.
        /// </summary>
        IReadOnlyList<SpellPower> Powers(Device device, int row, Member user);

        /// <summary>What a spell puts on somebody. Chance plays a part, so each one hit is asked for anew.</summary>
        /// <param name="target">The record of the monster or the character; null for none.</param>
        /// <param name="isFriend">Whether it is cast among friends, which turns harm into its cure.</param>
        /// <param name="factor">
        /// What the difficulty of the game makes of the strength: 1 leaves it, 2 doubles it. The caller has it, as it
        /// counts for weapons too.
        /// </param>
        IReadOnlyList<Effect> EffectsOn(Spell spell, GameRecord target, bool isFriend, float factor);

        /// <summary>The two bars that the bench shows; both empty for no device.</summary>
        DeviceBars Bars(Device device);

        /// <summary>How well a device suits a member, from 0 to 100; 0 for no device.</summary>
        float Affinity(Device device, Member user);

        /// <summary>
        /// What the search for the best gear goes by, as <see cref="IThings.WearBest"/> asks for it; null when no row
        /// puts anything out, and for no device.
        /// </summary>
        float? Worth(Device device, Member user);
    }

    /// <summary>What a row of a device does when it is used so many times at once. Nobody changes it.</summary>
    public sealed class Spell
    {
        public Spell(int kind, int strength, int cost, int grade, string name, IReadOnlyList<int> kindsOnNodes)
        {
            Kind = kind;
            Strength = strength;
            Cost = cost;
            Grade = grade;
            Name = name;
            KindsOnNodes = kindsOnNodes;
        }

        /// <summary>The kind of bugs that says what it does.</summary>
        public int Kind { get; }

        /// <summary>What the bugs of this kind put out in it.</summary>
        public int Strength { get; }

        /// <summary>The NRG that it takes.</summary>
        public int Cost { get; }

        /// <summary>From 1 to 6. Its name goes by it, and what a battle shows of it.</summary>
        public int Grade { get; }

        public string Name { get; }

        /// <summary>
        /// The kinds of the bugs that feed it from the device's nodes, the lowest first and each once. A battle shows
        /// something of each.
        /// </summary>
        public IReadOnlyList<int> KindsOnNodes { get; }
    }

    /// <summary>One row in a battle's list.</summary>
    public readonly struct SpellRow
    {
        public SpellRow(int row, string text, bool canChoose)
        {
            Row = row;
            Text = text;
            CanChoose = canChoose;
        }

        public int Row { get; }

        /// <summary>What the line says.</summary>
        public string Text { get; }

        /// <summary>Whether the player can take the line; else it is dim.</summary>
        public bool CanChoose { get; }
    }

    /// <summary>One power of a row in a battle's list.</summary>
    public readonly struct SpellPower
    {
        public SpellPower(int times, Spell spell, string text, SpellLack lack)
        {
            Times = times;
            Spell = spell;
            Text = text;
            Lack = lack;
        }

        /// <summary>How many times the row is used at once: 1, 2, 4 or 8.</summary>
        public int Times { get; }

        public Spell Spell { get; }

        /// <summary>What the line says: the spell's name, and marks behind it where lines would be alike.</summary>
        public string Text { get; }

        /// <summary>The player can take the line only when it lacks nothing; else it is dim.</summary>
        public SpellLack Lack { get; }
    }

    /// <summary>What keeps somebody from using a power.</summary>
    public enum SpellLack
    {
        Nothing,

        /// <summary>His colour does not go well enough with those of the row's bugs.</summary>
        Harmony,

        /// <summary>There is not enough left in his shield cell.</summary>
        Nrg,
    }

    /// <summary>Two bars, each from 0 to 100.</summary>
    public readonly struct DeviceBars
    {
        public DeviceBars(float power, float harmony)
        {
            Power = power;
            Harmony = harmony;
        }

        /// <summary>What the strongest row puts out.</summary>
        public float Power { get; }

        /// <summary>How near this comes to what the best bugs would make of the row.</summary>
        public float Harmony { get; }
    }
}
