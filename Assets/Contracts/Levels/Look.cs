using System.Numerics;
using Overdue.Models;

namespace Overdue.Levels
{
    /// <summary>What an entity looks like. Written by whoever changes it, read by who draws.</summary>
    public sealed class Look
    {
        /// <summary>The <see cref="Model"/> of a plain square, with which scenes cover the view.</summary>
        public const string SQUARE = "#2";

        /// <summary>
        /// The <see cref="Model"/> of a cube of four dimensions, which turns through itself.
        /// </summary>
        public const string HYPERCUBE = "#1";

        private string model;

        /// <summary>The index of the map's body that it is, such as a door's; 0 for one that is none.</summary>
        public int Body { get; set; }

        /// <summary>
        /// Its model as the game's data writes one, such as "models/clerk/clerk.mda!SUIT", for the part Models to read;
        /// null for one that has none. <see cref="SQUARE"/> and <see cref="HYPERCUBE"/> are in no file: who draws them
        /// makes them.
        /// </summary>
        public string Model
        {
            get => model;
            set
            {
                model = value;
                ModelsGiven++;
            }
        }

        /// <summary>
        /// How often it was given a model, also the same one again. Whoever has worked something out of the model can
        /// tell by this that it may be another one.
        /// </summary>
        public int ModelsGiven { get; private set; }

        /// <summary>
        /// The colour of a <see cref="SQUARE"/>: red, green and blue from 0 to 1. Black until a scene gives it one.
        /// </summary>
        public Vector3 SquareColor { get; set; }

        /// <summary>Whether it is not drawn, as a trigger never is, or somebody who has left.</summary>
        public bool IsHidden { get; set; }

        /// <summary>
        /// The one it is seen with, wherever it is itself, such as who holds it in the hand; null for one that is seen
        /// by itself. Written by who fastens it to the other.
        /// </summary>
        public Entity SeenWith { get; set; }

        /// <summary>
        /// How large the model is along its own axes. Who scales it from tick to tick asks
        /// <see cref="Entity.ScaleTo"/>.
        /// </summary>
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

        /// <summary>
        /// How strongly it glows as a scene makes it: the alpha by which it is drawn once more, see
        /// <see cref="Skin.Again"/>. 0 for one that does not.
        /// </summary>
        public float Glow { get; set; }

        /// <summary>What is added to the <see cref="Pass.Drift"/> of all its pictures.</summary>
        public Vector2 Drift { get; set; }
    }
}
