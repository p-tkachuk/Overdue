using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;

namespace Overdue.Stories
{
    /// <summary>
    /// A character's record: figures, gear and skills. The figures are numbers as they were last worked out, and a save
    /// has them as they are. Written by the parts Parties, Dialogs, Battles and Saves; read by everybody.
    /// </summary>
    public sealed class Member
    {
        public Member(string name) => Name = name;

        /// <summary>The name of the character's record in the game's data.</summary>
        public string Name { get; }

        public int Experience { get; set; }

        public int Level { get; set; }

        /// <summary>
        /// The level that the player has been told of. Whoever tells of a new one sets it. A save does not have it:
        /// whoever makes a member from a save sets it to <see cref="Level"/>.
        /// </summary>
        public int ToldLevel { get; set; }

        public Attributes Attributes { get; set; }

        public float Health { get; set; }

        public float MostHealth { get; set; }

        /// <summary>What is left in the shield cell, which pays for shields and for MysTech.</summary>
        public float Nrg { get; set; }

        public float MostNrg { get; set; }

        /// <summary>The most NRG that the cell gives at once.</summary>
        public int NrgAtOnce { get; set; }

        /// <summary>
        /// What battle skills are paid with. It fills in a battle. Outside of one nothing goes by it, whatever it is.
        /// </summary>
        public float Bouge { get; set; }

        public float MostBouge { get; set; }

        /// <summary>How many shields are up.</summary>
        public int Shields { get; set; }

        public int MostShields { get; set; }

        /// <summary>Added to beefiness and speed. It is 0 in all saves of the game that were seen.</summary>
        public int BodyBonus { get; set; }

        /// <summary>Added to both mystic figures. Also 0 in those saves.</summary>
        public int MindBonus { get; set; }

        /// <summary>What is worn, in the order in which it was put on.</summary>
        public IList<Thing> Worn { get; } = new List<Thing>();

        /// <summary>The battle skills by name, in the order in which they were learned.</summary>
        public IList<string> Skills { get; } = new List<string>();

        public IList<WorldSkill> WorldSkills { get; } = new List<WorldSkill>();

        /// <summary>
        /// Where the character stood when it was last in a level. It is not kept up for the leader and the companions
        /// in the level that is played: they stand where the level has them, and a save goes by that. Written by who
        /// takes a character out of a level, and by Saves.
        /// </summary>
        public Vector3 Place { get; set; }

        /// <summary>What a save had about it that no part understands, written back as it was. Null for none.</summary>
        public byte[] Unread { get; set; }

        /// <summary>The world skill of a name, which counts without case; null for none.</summary>
        public WorldSkill WorldSkill(string name) =>
            WorldSkills.FirstOrDefault(one => string.Equals(one.Name, name, StringComparison.OrdinalIgnoreCase));
    }

    /// <summary>What a character can do in the world outside of battles, such as opening locks.</summary>
    public sealed class WorldSkill
    {
        public WorldSkill(string name, float level)
        {
            Name = name;
            Level = level;
        }

        public string Name { get; }

        public float Level { get; set; }
    }

    /// <summary>The three figures from which those of a battle are worked out.</summary>
    public readonly struct Attributes
    {
        public Attributes(float might, float agility, float wisdom)
        {
            Might = might;
            Agility = agility;
            Wisdom = wisdom;
        }

        public float Might { get; }

        public float Agility { get; }

        public float Wisdom { get; }
    }
}
