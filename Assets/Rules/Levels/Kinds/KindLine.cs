using System;
using System.Numerics;

namespace Overdue.Levels
{
    /// <summary>Reads a class from its line of the game's table.</summary>
    internal static class KindLine
    {
        // The numbers of the fields, counted from 1. Vectors begin there and take three.
        private const int NAME = 1;
        private const int MODEL = 2;
        private const int SCALE = 3;
        private const int NATURE = 6;
        private const int LOWEST = 7;
        private const int HIGHEST = 10;
        private const int HAS_SHADOW = 13;
        private const int IS_SOLID = 14;
        private const int WALK_SPEED = 15;
        private const int RUN_SPEED = 16;
        private const int SPEED = 17;
        private const int HAS_LAMP = 18;
        private const int SEQUENCE = 20;
        private const int DESCRIPTION = 24;

        private const string NO_MODEL = "nomodel";
        private const string SHADOW = "shadow";

        /// <param name="line">Without its end.</param>
        /// <returns>Null for a line that has no class, such as a remark.</returns>
        public static EntityKind Read(string line)
        {
            if (string.IsNullOrWhiteSpace(line) || IsRemark(line))
            {
                return null;
            }

            var fields = new KindFields(line);
            string name = fields.Text(NAME);
            if (name.Length == 0)
            {
                return null;
            }

            string word = fields.Text(NATURE).ToLowerInvariant();
            Nature nature = NatureOf(word);
            bool hasGait = HasGait(word);
            bool hasBox = nature != Nature.Sprite;
            return new EntityKind(
                name, nature, ModelOf(fields.Text(MODEL)), fields.Vector(SCALE),
                hasBox ? fields.Vector(LOWEST) : Vector3.Zero, hasBox ? fields.Vector(HIGHEST) : Vector3.Zero,
                fields.Number(IS_SOLID) != 0, fields.Number(HAS_LAMP) != 0,
                hasGait ? fields.Number(WALK_SPEED) : 0, hasGait ? fields.Number(RUN_SPEED) : 0, fields.Number(SPEED),
                nature == Nature.Member && fields.Has(SEQUENCE) ? fields.Text(SEQUENCE) : null,
                fields.Text(DESCRIPTION), fields.Text(HAS_SHADOW).Equals(SHADOW, StringComparison.OrdinalIgnoreCase));
        }

        private static bool IsRemark(string line) =>
            line.StartsWith(";", StringComparison.Ordinal) || line.StartsWith("//", StringComparison.Ordinal);

        private static string ModelOf(string written) =>
            written.Length == 0 || written.Equals(NO_MODEL, StringComparison.OrdinalIgnoreCase) ? null : written;

        // One with a word that is not known stays where it is put.
        private static Nature NatureOf(string word) => word switch
        {
            "pickup" => Nature.Pickup,
            "container" => Nature.Chest,
            "bugspawn" => Nature.Nest,
            "trashspawn" => Nature.Nest,
            "noclip" => Nature.Puppet,
            "char" => Nature.Character,
            "bipidri" => Nature.Character,
            "lottobot" => Nature.Character,
            "playerchar" => Nature.Member,
            "charfly" => Nature.Flyer,
            "scavenger" => Nature.Scavenger,
            "floater" => Nature.Floater,
            "charhover" => Nature.Hoverer,
            "charroll" => Nature.Roller,
            "keyitem" => Nature.KeyItem,
            "sprite" => Nature.Sprite,
            _ => Nature.Thing,
        };

        // For all others the table has numbers too, but they mean nothing.
        private static bool HasGait(string word) =>
            word is "char" or "playerchar" or "bipidri" or "charfly" or "floater" or "charhover" or "charroll";
    }
}
