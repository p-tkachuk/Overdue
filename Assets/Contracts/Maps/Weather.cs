using System.Collections.Generic;
using System.Numerics;

namespace Overdue.Maps
{
    /// <summary>
    /// The sky and the fog of a level as they are now. Held by the level; made and changed by <see cref="IWeathers"/>
    /// alone, read by who draws.
    /// </summary>
    public sealed class Weather
    {
        public Sky Sky { get; set; }

        /// <summary>
        /// How long this sky has been there, in seconds. By this it turns. It goes on in every frame and not by ticks, so
        /// who draws the sky adds nothing to it.
        /// </summary>
        public double SkySeconds { get; set; }

        public Fog Fog { get; set; }

        /// <summary>What the fog is changing to; the same as <see cref="Fog"/> when it is not changing.</summary>
        public Fog FogAhead { get; set; }

        /// <summary>For how long it goes on changing, in seconds.</summary>
        public double FogSeconds { get; set; }
    }

    /// <summary>What is painted on the box around the eye. It never changes.</summary>
    public sealed class Sky
    {
        public Sky(IReadOnlyList<string> pictures, float degreesPerSecond, Vector3 axis)
        {
            Pictures = pictures;
            DegreesPerSecond = degreesPerSecond;
            Axis = axis;
        }

        /// <summary>
        /// The names of the pictures of the six sides, such as "graphics/sky/duskrt"; none for a black sky.
        /// </summary>
        public IReadOnlyList<string> Pictures { get; }

        /// <summary>
        /// How far the box turns around <see cref="Axis"/> in a second: 0 for a still one, and above 0 counterclockwise for
        /// one who looks against the axis.
        /// </summary>
        public float DegreesPerSecond { get; }

        /// <summary>Of any length; nothing when it does not turn.</summary>
        public Vector3 Axis { get; }
    }

    /// <summary>
    /// The fog that is everywhere. What lies some units ahead of the eye, measured along the way it looks, shows
    /// e^(-Density * units) of its own colour, and for the rest that of the fog. The sky has no fog before it.
    /// </summary>
    public readonly struct Fog
    {
        public Fog(float density, Vector3 color)
        {
            Density = density;
            Color = color;
        }

        /// <summary>0 for no fog.</summary>
        public float Density { get; }

        /// <summary>Red, green and blue; what is above 1 or below 0 is limited when it is drawn.</summary>
        public Vector3 Color { get; }
    }
}
