using System.Numerics;

namespace Overdue.Levels
{
    /// <summary>
    /// What the game's table says of a class, and so of everybody and everything of that class. It never changes. Made
    /// by the part Levels; read by all who have to know what somebody is.
    /// </summary>
    public sealed class EntityKind
    {
        /// <param name="model">Null for one without.</param>
        /// <param name="scale">Left out, 1 along each axis.</param>
        public EntityKind(
            string name, Nature nature, string model = null, Vector3? scale = null, Vector3 lowest = default,
            Vector3 highest = default, bool isSolid = false, bool hasLamp = false, float walkSpeed = 0f,
            float runSpeed = 0f, float speed = 0f, string sequence = null, string description = "",
            bool hasShadow = false)
        {
            Name = name;
            Nature = nature;
            Model = model;
            Scale = scale ?? Vector3.One;
            Lowest = lowest;
            Highest = highest;
            IsSolid = isSolid;
            HasLamp = hasLamp;
            WalkSpeed = walkSpeed;
            RunSpeed = runSpeed;
            Speed = speed;
            Sequence = sequence;
            Description = description;
            HasShadow = hasShadow;
        }

        /// <summary>The name of the class, as the table writes it. Names count without case.</summary>
        public string Name { get; }

        public Nature Nature { get; }

        /// <summary>
        /// Its model as the game's data writes one, such as "models/clerk/clerk.mda!SUIT"; null for one that is not
        /// drawn.
        /// </summary>
        public string Model { get; }

        /// <summary>How large the model is along its own axes, before the map makes it larger or smaller.</summary>
        public Vector3 Scale { get; }

        /// <summary>The corners of the box around the place. No scale changes it.</summary>
        public Vector3 Lowest { get; }

        public Vector3 Highest { get; }

        /// <summary>Whether others run into its box.</summary>
        public bool IsSolid { get; }

        /// <summary>Whether the lamp of the world shines on it.</summary>
        public bool HasLamp { get; }

        /// <summary>
        /// The speed that its walking animation is made for, in units a second: so far it also gets in one turn of it.
        /// That is for a scale of 1 along the model's Y axis; with another one it is as many times that. 0 for one
        /// without a gait.
        /// </summary>
        public float WalkSpeed { get; }

        /// <summary>The same for running.</summary>
        public float RunSpeed { get; }

        /// <summary>How far it goes in a tick when it walks by itself. No scale changes it.</summary>
        public float Speed { get; }

        /// <summary>
        /// The entry of the dialogs that a <see cref="Nature.Member"/> has when the map gives it none; null for all
        /// others.
        /// </summary>
        public string Sequence { get; }

        /// <summary>A few words about it, for our own tools. Empty for some.</summary>
        public string Description { get; }

        /// <summary>
        /// Whether the table gives it a shadow on the floor. Nobody draws one, as the first program does not either unless
        /// it is told to; but a save says it.
        /// </summary>
        public bool HasShadow { get; }
    }

    /// <summary>What somebody or something is by nature: whether it moves, and what can be done with it.</summary>
    public enum Nature
    {
        /// <summary>It stays where it is put, such as a lamp or a crate.</summary>
        Thing,

        /// <summary>It can be picked up.</summary>
        Pickup,

        /// <summary>It can be opened, and there may be something in it.</summary>
        Chest,

        /// <summary>A heap that bugs live in.</summary>
        Nest,

        /// <summary>
        /// It goes through walls, and only where a scene or a dialog moves it, such as a car that flies past.
        /// </summary>
        Puppet,

        /// <summary>Somebody who stands on the ground and can walk.</summary>
        Character,

        /// <summary>The same, and one of those who can be in the party.</summary>
        Member,

        /// <summary>The same, but it follows no path of the map's.</summary>
        Scavenger,

        /// <summary>Somebody who flies.</summary>
        Flyer,

        /// <summary>
        /// Somebody who floats, hovers or rolls. The first program moves each of the three in a way of its own. Here
        /// nobody moves them yet: they stay where they are put, and only a save tells them apart.
        /// </summary>
        Floater,
        Hoverer,
        Roller,

        /// <summary>
        /// Something that the first program moves as it moves who walks, though it is nobody. Here it stays where it is
        /// put.
        /// </summary>
        KeyItem,

        /// <summary>A flat picture that stands in the level. It has no box.</summary>
        Sprite,
    }
}
