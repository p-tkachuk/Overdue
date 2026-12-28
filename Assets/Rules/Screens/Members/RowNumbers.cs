using System;
using Overdue.Mystech;
using Overdue.Parties;
using Overdue.Stories;

namespace Overdue.Screens
{
    /// <summary>What a member's device is worth to him.</summary>
    internal readonly struct DeviceNumbers
    {
        public DeviceNumbers(float power, float affinity)
        {
            Power = power;
            Affinity = affinity;
        }

        public float Power { get; }

        public float Affinity { get; }
    }

    /// <summary>
    /// The numbers of a member for the rows of <see cref="FigureRow"/>. For a weapon and a device that he does not have
    /// they are <see cref="MemberBars.NONE"/>.
    /// </summary>
    internal readonly struct RowNumbers
    {
        private readonly Attributes attributes;
        private readonly BattleFigures figures;
        private readonly float weapon;
        private readonly DeviceNumbers device;

        public RowNumbers(Attributes attributes, BattleFigures figures, float weapon, DeviceNumbers device)
        {
            this.attributes = attributes;
            this.figures = figures;
            this.weapon = weapon;
            this.device = device;
        }

        /// <summary>The same with another device.</summary>
        public RowNumbers With(DeviceNumbers other) => new RowNumbers(attributes, figures, weapon, other);

        public float Of(FigureRow row) => row switch
        {
            FigureRow.Might => attributes.Might,
            FigureRow.Agility => attributes.Agility,
            FigureRow.Wisdom => attributes.Wisdom,
            FigureRow.Beefiness => figures.Beefiness,
            FigureRow.Beat => figures.Beat,
            FigureRow.Speed => figures.Speed,
            FigureRow.BeatBlock => figures.Block,
            FigureRow.MysBeat => figures.MysticBeat,
            FigureRow.MysBlock => figures.MysticBlock,
            FigureRow.Weapon => weapon,
            FigureRow.MysPower => device.Power,
            FigureRow.MysAffinity => device.Affinity,
            _ => throw new ArgumentOutOfRangeException(nameof(row)),
        };

        /// <summary>
        /// Where the row has its mark: for what a battle goes by at the attributes that it comes from, so that the
        /// player sees what gear adds, and else at the number itself.
        /// </summary>
        public float MarkOf(FigureRow row) => row switch
        {
            FigureRow.Beefiness => attributes.Might,
            FigureRow.Beat => Mean(attributes.Might, attributes.Agility),
            FigureRow.Speed => attributes.Agility,
            FigureRow.BeatBlock => Mean(attributes.Agility, attributes.Wisdom),
            FigureRow.MysBeat => attributes.Wisdom,
            FigureRow.MysBlock => Mean(attributes.Wisdom, attributes.Might),
            _ => Of(row),
        };

        private static float Mean(float one, float other) => MathF.Truncate((one + other) / 2f);
    }

    /// <summary>Reads these numbers from a member's record and from the rules of gear.</summary>
    internal sealed class RowNumbersReader
    {
        private const string RATING = "weapon_rating";
        private const float BEST_RATING = 6f, PER_RATING = 15f;

        private readonly IMembers members;
        private readonly IThings things;
        private readonly IDevices devices;
        private readonly ISpells spells;
        private readonly WornGear gear;

        public RowNumbersReader(IMembers members, IThings things, IDevices devices, ISpells spells, WornGear gear)
        {
            this.members = members;
            this.things = things;
            this.devices = devices;
            this.spells = spells;
            this.gear = gear;
        }

        public RowNumbers Read(Member member)
        {
            BattleFigures figures = members.Figures(
                member.Attributes, member.BodyBonus, member.MindBonus, things.EffectsOf(member));
            return new RowNumbers(member.Attributes, figures, WeaponOf(member), ReadDevice(member));
        }

        public DeviceNumbers ReadDevice(Member member)
        {
            if (!gear.TryFind(member, Slot.Mystech, out Thing worn, out _))
            {
                return new DeviceNumbers(MemberBars.NONE, MemberBars.NONE);
            }

            Device device = devices.Look(worn);
            return new DeviceNumbers(spells.Bars(device).Power, spells.Affinity(device, member));
        }

        private float WeaponOf(Member member) => gear.TryFind(member, Slot.Weapon, out _, out GameRecord weapon)
            ? PER_RATING * Math.Min(BEST_RATING, weapon.Number(RATING))
            : MemberBars.NONE;
    }
}
