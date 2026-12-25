using System;

namespace Overdue.Saves
{
    /// <summary>
    /// Writes what fog and streams of sparks have in their new blocks: a message that is a row of digits, some of which
    /// stand there as numbers too.
    /// </summary>
    internal static class NewSparks
    {
        // What a fog has that says nothing.
        private const string NO_FOG = "0";

        // Where the message of sparks has two of its numbers, how long they are, and the base of their digits.
        private const int NUMBER_AT = 12;
        private const int NUMBER_LENGTH = 2;
        private const int NUMBER_BASE = 10;
        private const int BITS_AT = 33;
        private const int BITS_LENGTH = 8;
        private const int BITS_BASE = 16;

        // By their values. A base of 10 has the first ten of them.
        private const string DIGITS = "0123456789ABCDEF";

        /// <param name="block">Of one of these classes, with all that its words say.</param>
        public static void Write(NewBlock block)
        {
            Draft numbers = block.Numbers;
            string message = block.Text(WordKeys.MESSAGE);
            bool isFog = block.Class == Classes.FOG;
            numbers.Whole(NewPlaces.HAS_MESSAGE, 1);
            numbers.Bits(EntityPlaces.LOOK_BITS, BitOf(block.Class), true);
            numbers.Field(
                NewPlaces.MESSAGE_AGAIN, NewPlaces.MESSAGE_SIZE, isFog && message.Length == 0 ? NO_FOG : message);
            if (!isFog)
            {
                int bits = block.Whole(WordKeys.PARTICLE_BITS);
                numbers.Whole(NewPlaces.SPARKS_NUMBER, NumberIn(message, NUMBER_AT, NUMBER_LENGTH, NUMBER_BASE));
                numbers.Whole(
                    NewPlaces.SPARKS_BITS, bits != 0 ? bits : NumberIn(message, BITS_AT, BITS_LENGTH, BITS_BASE));
            }
        }

        private static int BitOf(string name) => name switch
        {
            Classes.FOG => EntityBits.IS_FOG,
            Classes.PARTICLES => EntityBits.IS_PARTICLES,
            _ => EntityBits.IS_SPEW,
        };

        // Up to the first letter that is no digit. A number that begins with a high digit keeps its four bytes.
        private static int NumberIn(string message, int at, int length, int ofBase)
        {
            int number = 0;
            for (int index = at; index < Math.Min(at + length, message.Length); index++)
            {
                int digit = DIGITS.IndexOf(char.ToUpperInvariant(message[index]));
                if (digit < 0 || digit >= ofBase)
                {
                    break;
                }

                number = unchecked(number * ofBase + digit);
            }

            return number;
        }
    }
}
