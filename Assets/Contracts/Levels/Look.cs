using System.Numerics;
using Overdue.Models;

namespace Overdue.Levels
{
    /// <summary>What an entity looks like. Written by whoever changes it, read by who draws.</summary>
    public sealed class Look
    {
        /// <summary>The index of the map's body that it is, such as a door's; 0 for one that is none.</summary>
        public int Body { get; set; }

        /// <summary>
        /// Its model as the game's data writes one, such as "models/clerk/clerk.mda!SUIT", for the part Models to read;
        /// null for one that has none.
        /// </summary>
        public string Model { get; set; }

        /// <summary>Whether it is not drawn, as a trigger never is, or somebody who has left.</summary>
        public bool IsHidden { get; set; }

        /// <summary>How large the model is along its own axes.</summary>
        public Vector3 Scale { get; set; } = Vector3.One;

        /// <summary>Whether the scale goes for the whole model, see <see cref="Stance.ScalesWhole"/>.</summary>
        public bool ScalesWhole { get; set; }

        /// <summary>
        /// How far from the entity's place the model is drawn, along the map's axes. It is only drawn there, and still
        /// met where it stands.
        /// </summary>
        public Vector3 Offset { get; set; }

        /// <summary>What it shows of its model.</summary>
        public Moment Moment { get; set; }

        /// <summary>How far each <see cref="FaceChannel"/> of its face is open, from 0 to 1.</summary>
        public float[] Face { get; } = new float[FaceChannel.COUNT];

        /// <summary>How it is lit, with the lamp that shines on it.</summary>
        public Lighting Lighting { get; set; }

        /// <summary>
        /// <see cref="Models.Blend.Covers"/> for one that is drawn as its model says. Otherwise all of it is seen
        /// through, by <see cref="Alpha"/>.
        /// </summary>
        public Blend Blend { get; set; }

        /// <summary>
        /// How much is seen of one that is seen through, from 0 to 1. Some models ask for it even if it is not, see
        /// <see cref="Pass.TakesThingsAlpha"/>.
        /// </summary>
        public float Alpha { get; set; }

        /// <summary>What is added to the <see cref="Pass.Drift"/> of all its pictures.</summary>
        public Vector2 Drift { get; set; }
    }
}
