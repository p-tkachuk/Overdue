using System;
using System.IO;
using Overdue.Chance;

namespace Overdue.Pictures
{
    /// <summary>Makes two layers that move through each other from the settings of their file.</summary>
    internal static class LayersReader
    {
        private const string MOTHER = "mother";
        private const string FATHER = "father";
        private const string PALETTE = "palette";

        // Behind the name of the layer.
        private const string MOVE = "_move";
        private const string SPEED_LEFT = "_vx";
        private const string SPEED_UP = "_vy";
        private const string SPEED = "_speed";
        private const string STRENGTH = "_strength";
        private const string RATE = "_rate";

        private const string NONE = "none";
        private const string SCROLL = "scroll";
        private const string WANDER = "wander";

        private const double USUAL_SPEED = 0.3;
        private const double USUAL_STRENGTH = 1;
        private const double USUAL_RATE = 0.6;

        /// <exception cref="InvalidDataException">It cannot be read, or a picture that it names cannot.</exception>
        public static Picture Read(Settings head, int width, int height, NamedPictures pictures)
        {
            var movement = new Layers(
                ReadLayer(head, MOTHER, pictures), ReadLayer(head, FATHER, pictures),
                new LayerColors(pictures.Read(head.Word(PALETTE))), width, height);
            return new Picture(width, height, movement.First, movement.HasAlpha, null, movement);
        }

        private static Layer ReadLayer(Settings head, string name, NamedPictures pictures) =>
            new Layer(pictures.Read(head.Word(name)), ReadMove(head, name));

        private static Func<Dice, LayerDrift> ReadMove(Settings head, string name)
        {
            string move = head.Word(name + MOVE, NONE);
            switch (move)
            {
                case NONE:
                    return dice => new ScrollingDrift(0, 0);
                case SCROLL:
                    double left = head.Number(name + SPEED_LEFT, 0);
                    double up = head.Number(name + SPEED_UP, 0);
                    return dice => new ScrollingDrift(left, up);
                case WANDER:
                    double speed = head.Number(name + SPEED, USUAL_SPEED);
                    double strength = Math.Clamp(head.Number(name + STRENGTH, USUAL_STRENGTH), 0, 1);
                    double rate = Math.Clamp(head.Number(name + RATE, USUAL_RATE), 0, 1);
                    return dice => new WanderingDrift(dice, speed, strength, rate);
                default:
                    throw new InvalidDataException($"A layer cannot move by {move}.");
            }
        }
    }
}
