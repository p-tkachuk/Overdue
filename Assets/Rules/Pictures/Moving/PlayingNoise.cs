using Overdue.Chance;

namespace Overdue.Pictures
{
    /// <summary>Noise that is being played.</summary>
    internal sealed class PlayingNoise : MovingPicture
    {
        // One throw of the dice gives as many bytes as it can.
        private const int BYTES_A_THROW = 3;
        private const int BITS_A_BYTE = 8;
        private const int SIDES = 1 << (BYTES_A_THROW * BITS_A_BYTE);

        private readonly bool isColor;
        private readonly bool hasAlpha;
        private readonly Dice dice;

        private int thrown;
        private int bytesLeft;

        public PlayingNoise(Channels channels, byte[] first, Dice dice)
            : base(first)
        {
            isColor = channels == Channels.Color || channels == Channels.ColorAlpha;
            hasAlpha = PixelKind.HasAlpha(channels);
            this.dice = dice;
        }

        protected override bool Move(double seconds)
        {
            for (int at = 0; at < Pixels.Length; at += Picture.PIXEL_SIZE)
            {
                byte red = NextByte();
                Pixels[at] = red;
                Pixels[at + 1] = isColor ? NextByte() : red;
                Pixels[at + 2] = isColor ? NextByte() : red;
                if (hasAlpha)
                {
                    Pixels[at + Pixel.ALPHA] = NextByte();
                }
            }

            return true;
        }

        private byte NextByte()
        {
            if (bytesLeft == 0)
            {
                thrown = dice.Below(SIDES);
                bytesLeft = BYTES_A_THROW;
            }

            byte next = (byte)thrown;
            thrown >>= BITS_A_BYTE;
            bytesLeft--;
            return next;
        }
    }
}
