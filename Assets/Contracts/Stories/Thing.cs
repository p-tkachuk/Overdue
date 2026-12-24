using System;
using System.Collections.Generic;
using System.Linq;

namespace Overdue.Stories
{
    /// <summary>
    /// Something that is carried, worn or for sale: one of the game's records and how many of it there are. What the
    /// record says holds for all things of the name; a thing can have values of its own beside it.
    /// </summary>
    public sealed class Thing
    {
        public Thing(string name, int count = 1)
        {
            Name = name;
            Count = count;
        }

        /// <summary>The name of its record in the game's data.</summary>
        public string Name { get; }

        public int Count { get; set; }

        /// <summary>
        /// Where it differs from its record, in the order of a save. Beside those that this program knows, a save's own
        /// ones stay here as they were.
        /// </summary>
        public IList<OwnValue> Own { get; } = new List<OwnValue>();

        /// <summary>The value of its own of a key, which counts without case; null for none.</summary>
        public OwnValue Find(string key) =>
            Own.FirstOrDefault(one => string.Equals(one.Key, key, StringComparison.OrdinalIgnoreCase));

        /// <summary>Sets a value. It stands where the one of its key was, and a new key stands last.</summary>
        public void Set(OwnValue value)
        {
            OwnValue before = Find(value.Key);
            if (before == null)
            {
                Own.Add(value);
            }
            else
            {
                Own[Own.IndexOf(before)] = value;
            }
        }
    }

    /// <summary>A value that a thing has for itself.</summary>
    public sealed class OwnValue
    {
        /// <summary>The key of what is inside a MysTech device. Its bytes are for the part MysTech to read.</summary>
        public const string INSIDE = "mystech_host";

        /// <summary>The key of a name that the player has given to a thing.</summary>
        public const string GIVEN_NAME = "host_name";

        /// <summary>The key of the NRG that is left in a shield cell, a whole number.</summary>
        public const string CHARGE = "current_nrg";

        public OwnValue(string key, int whole)
        {
            Key = key;
            Kind = OwnKind.Whole;
            Whole = whole;
        }

        public OwnValue(string key, float number)
        {
            Key = key;
            Kind = OwnKind.Number;
            Number = number;
        }

        public OwnValue(string key, string text)
        {
            Key = key;
            Kind = OwnKind.Text;
            Text = text;
        }

        /// <param name="whole">A number that names the bytes within a save.</param>
        public OwnValue(string key, int whole, byte[] bytes)
        {
            Key = key;
            Kind = OwnKind.Bytes;
            Whole = whole;
            Bytes = bytes;
        }

        public string Key { get; }

        public OwnKind Kind { get; }

        public int Whole { get; }

        public float Number { get; }

        /// <summary>Null for the other kinds.</summary>
        public string Text { get; }

        /// <summary>Null for the other kinds.</summary>
        public byte[] Bytes { get; }
    }

    /// <summary>What a value is, by the number that a save gives it.</summary>
    public enum OwnKind
    {
        Whole = 0,
        Number = 1,
        Text = 2,
        Bytes = 3,
    }
}
