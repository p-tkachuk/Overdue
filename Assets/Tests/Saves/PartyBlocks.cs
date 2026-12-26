using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace Overdue.Tests
{
    /// <summary>The blocks of the party as they stand in a file, made of what is in them.</summary>
    internal static class PartyBlocks
    {
        public const uint PARTY = 1242942782, BOX = 654324, MEMBERS = 654321, SHOPS = 654323, WAITING = 654325, WORTH = 654326;

        /// <summary>The whole numbers that stand before values of a thing's own, before battles, and before the shops.</summary>
        public const int OWN = -559038737, FOUGHT = -1159913905, OF_SHOPS = 1495282175;

        /// <summary>The figures of a member of whom nothing is known: 92 bytes with their length.</summary>
        public static readonly byte[] NO_FIGURES = Row(92, new byte[92]);

        /// <summary>A name with nothing else: no gear, no figures, no skills, at 0 0 0.</summary>
        public static byte[] Member(string name, float x = 0f, float y = 0f, float z = 0f) =>
            Row(name, 0, NO_FIGURES, 0, 0, x, y, z);

        /// <summary>
        /// The bytes of what is given, one behind the other: a whole number, a number, a byte, a text with its length before
        /// it, or bytes as they are.
        /// </summary>
        public static byte[] Row(params object[] all) => all.SelectMany(one => one switch
        {
            int whole => BitConverter.GetBytes(whole),
            float number => BitConverter.GetBytes(number),
            byte single => new[] { single },
            string text => WrittenSave.Text(text),
            byte[] bytes => bytes,
            _ => throw new ArgumentException(one?.GetType().Name),
        }).ToArray();

        public static (uint, uint, byte[]) Box(byte petals) => (PARTY, BOX, PetalsAlone.BlockOf(petals));

        public static (uint, uint, byte[]) Party(params object[] all) => (PARTY, MEMBERS, Row(all));

        /// <summary>Those who are in the party and the others, who leads, and nothing else.</summary>
        public static (uint, uint, byte[]) PartyOf(byte[][] members, byte[][] others, string leader) =>
            Party(0, members.Length, WrittenSave.Joined(members), others.Length, WrittenSave.Joined(others), 0, leader, 0);

        public static (uint, uint, byte[]) Shops(params object[] all) => (PARTY, SHOPS, Row(all.Prepend(OF_SHOPS).ToArray()));

        public static (uint, uint, byte[]) Waiting(params object[] all) => (PARTY, WAITING, Row(all));

        /// <summary>The nine blocks of what experience is worth, without anything behind the name.</summary>
        public static (uint, uint, byte[])[] Worth(string name, params float[] numbers) =>
            Worth(Encoding.ASCII.GetBytes(name).Concat(new byte[257]).Take(257).ToArray(), numbers);

        /// <param name="stretch">The 257 bytes of which all nine are made.</param>
        public static (uint, uint, byte[])[] Worth(byte[] stretch, params float[] numbers) => numbers
            .Select((number, index) => (PARTY, WORTH, Row((byte)(index + 2), number, stretch.Skip(4).ToArray())))
            .Prepend((PARTY, WORTH, Row((byte)1, stretch))).ToArray();

        /// <summary>Those that every save has, when nothing has happened yet.</summary>
        public static IEnumerable<(uint Module, uint Kind, byte[] Bytes)> OfNothing() =>
            new[] { Box(0), Party(0, 0, 0, 0, string.Empty, 0), Shops(0) }
                .Concat(Worth(string.Empty, 1f, 1f, 1000f, 1f, 10f, 0f, 100f, 0f));
    }
}
