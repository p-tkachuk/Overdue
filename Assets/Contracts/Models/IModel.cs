using System;
using System.Collections.Generic;
using System.Numerics;

namespace Overdue.Models
{
    /// <summary>
    /// A model as its files have it. It never changes, and may be asked from any thread. Made by the part Models, and
    /// kept by <c>IKept</c>; asked by who draws it, by Animations for its sequences, and by Scenes and Particles for
    /// the spots that things hang on.
    /// </summary>
    /// <remarks>
    /// Its places are in its own space: map units, Z up, X the way it faces. Nothing here is scaled, turned or moved
    /// but what <see cref="Stand"/> says.
    /// </remarks>
    public interface IModel
    {
        /// <summary>
        /// What it is drawn as, one after the other: a body, a coat, a pair of glasses. At least one.
        /// </summary>
        IReadOnlyList<ModelSurface> Surfaces { get; }

        /// <summary>How many places it has, which are moved from frame to frame.</summary>
        int PlaceCount { get; }

        /// <summary>At least 1.</summary>
        int FrameCount { get; }

        /// <summary>What it can do, in the order of the frames. Not every frame is in one.</summary>
        IReadOnlyList<Sequence> Sequences { get; }

        /// <summary>About how many bytes it takes up.</summary>
        long Size { get; }

        /// <summary>How it looks. The same look is the same object each time.</summary>
        /// <param name="name">The look that was asked for by name; null for none.</param>
        /// <param name="holds">
        /// Whether a condition holds now, written as the dialogs write theirs. Asked only when no name is given, and
        /// each time anew.
        /// </param>
        /// <returns>Null for a model that is not to be seen.</returns>
        ModelLook Look(string name, Func<string, bool> holds);

        /// <summary>
        /// The names of its looks, in the order of its file. Empty for a model whose looks no text names.
        /// </summary>
        IReadOnlyList<string> LookNames { get; }

        /// <summary>Its shape at a moment.</summary>
        /// <param name="places">Gets a place for each of <see cref="PlaceCount"/>.</param>
        /// <param name="normals">
        /// Gets for each of them the way out of the model, about 1 long. Empty for one who does not need them.
        /// </param>
        void Pose(Moment moment, Span<Vector3> places, Span<Vector3> normals);

        /// <summary>Whether it has a face that <see cref="MoveFace"/> can move.</summary>
        bool HasFace { get; }

        /// <summary>
        /// Moves the face of a shape as somebody speaks or blinks. It changes the places that <see cref="Pose"/> gave,
        /// and leaves those of a model without a face as they are. The normals stay.
        /// </summary>
        /// <param name="moment">That of the shape.</param>
        /// <param name="channels">
        /// How far each of <see cref="FaceChannel"/> is open, from 0 to 1. What is missing at the end is closed.
        /// </param>
        void MoveFace(Moment moment, ReadOnlySpan<float> channels, Span<Vector3> places);

        /// <summary>The box around all its places in a frame.</summary>
        Box BoxOf(int frame);

        /// <summary>
        /// The number of a spot on it, such as a hand, by its name in any case or by "#" and the number itself.
        /// </summary>
        /// <returns>False when it has none of that name.</returns>
        bool TryFindSpot(string name, out int spot);

        /// <summary>Where a spot is at a moment.</summary>
        /// <param name="standing">Of the same moment.</param>
        Spot SpotAt(int spot, Moment moment, in Standing standing);

        /// <summary>Where it is in the map at a moment, when somebody stands like this.</summary>
        Standing Stand(in Stance stance, Moment moment);
    }

    /// <summary>What a model shows: a frame, or something between two of them.</summary>
    public readonly struct Moment
    {
        /// <param name="share">How far it is from the one frame to the next, from 0 to 1.</param>
        public Moment(int frame, int next, float share)
        {
            Frame = frame;
            Next = next;
            Share = share;
        }

        /// <summary>A single frame.</summary>
        public Moment(int frame)
            : this(frame, frame, 0f)
        {
        }

        public int Frame { get; }

        public int Next { get; }

        public float Share { get; }
    }

    /// <summary>
    /// What a face can do, by number. The level's record has for each how far it is open; what is spoken and scenes
    /// open and close them.
    /// </summary>
    /// <remarks>
    /// The mouth has the first ten: 0 to 8 are nine ways to open it, called A to I, and 9 keeps it shut. 10 shuts the
    /// eyes, and 11 to 14 turn them. 15 to 17 show what blows did to a face. The others have no meaning of their own.
    /// </remarks>
    public static class FaceChannel
    {
        public const int COUNT = 25;
    }

    /// <summary>Frames that belong together, such as a step or a wave of the hand.</summary>
    public readonly struct Sequence
    {
        /// <summary>How many frames are shown in a second when nothing says otherwise.</summary>
        public const float PACE = 10f;

        public Sequence(string name, int first, int count)
        {
            Name = name;
            First = first;
            Count = count;
        }

        /// <summary>In lower case, such as "walk_a": what it does, and a letter for the way it does it.</summary>
        public string Name { get; }

        /// <summary>Its first frame.</summary>
        public int First { get; }

        public int Count { get; }
    }

    /// <summary>A box along the axes: the corner where all three are lowest, and that where they are highest.</summary>
    public readonly struct Box
    {
        public Box(Vector3 lowest, Vector3 highest)
        {
            Lowest = lowest;
            Highest = highest;
        }

        public Vector3 Lowest { get; }

        public Vector3 Highest { get; }
    }
}
