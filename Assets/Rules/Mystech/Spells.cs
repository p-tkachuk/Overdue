using System;
using System.Collections.Generic;
using System.Threading;
using Overdue.Chance;
using Overdue.Files;
using Overdue.Parties;
using Overdue.Stories;

namespace Overdue.Mystech
{
    /// <summary>What MysTech devices do, by the tables and records of the game's data.</summary>
    public sealed class Spells : ISpells
    {
        // Read when the first one asks. Its value is null when the copy lacks something of the data.
        private readonly Lazy<SpellBook> book;

        public Spells(IGameTexts texts, IGameRecords records, IBugs bugs, Dice dice)
        {
            book = new Lazy<SpellBook>(
                () => SpellBook.Read(texts, records, bugs, dice), LazyThreadSafetyMode.None);
        }

        public Spell Look(Device device, int row, int times)
        {
            DeviceRow found = Find(device, row);
            return found == null ? null : book.Value?.Maker.Make(found, times);
        }

        public IReadOnlyList<SpellRow> Rows(Device device, Member user) =>
            (device == null ? null : book.Value?.Lists.Rows(device, user)) ?? Array.Empty<SpellRow>();

        public IReadOnlyList<SpellPower> Powers(Device device, int row, Member user)
        {
            DeviceRow found = Find(device, row);
            return (found == null ? null : book.Value?.Lists.Powers(found, user)) ?? Array.Empty<SpellPower>();
        }

        public IReadOnlyList<Effect> EffectsOn(Spell spell, GameRecord target, bool isFriend, float factor) =>
            (spell == null ? null : book.Value?.Effects.On(spell, target, isFriend, factor)) ?? Array.Empty<Effect>();

        public DeviceBars Bars(Device device) =>
            (device == null ? null : book.Value?.Worth.Bars(device)) ?? default;

        public float Affinity(Device device, Member user) =>
            (device == null ? null : book.Value?.Worth.Affinity(device, user)) ?? 0f;

        public float? Worth(Device device, Member user) =>
            device == null ? null : book.Value?.Worth.Sum(device, user);

        // Null for a row without a bug in its slots, and for no device.
        private static DeviceRow Find(Device device, int row)
        {
            DeviceRow found = device == null ? null : new DeviceRow(device, row);
            return found?.HasBugs == true ? found : null;
        }
    }
}
