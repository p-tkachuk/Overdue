using System;
using System.Collections.Generic;
using System.Numerics;
using Overdue.Levels;
using Overdue.Pictures;

namespace Overdue.Showing
{
    /// <summary>
    /// What a frame shows besides the level itself. The rules fill it anew in every frame. Held by Play; read by
    /// Unity's side.
    /// </summary>
    public sealed class Shown
    {
        /// <summary>Where the picture is taken from, and its angle of view.</summary>
        public Eye Eye { get; set; }

        /// <summary>
        /// A colour over the view, with how strong it is, under all <see cref="Cutouts"/>: a flash, or the black behind
        /// a menu that fills the screen. When two such things are seen at once, the upper one is a cutout that covers
        /// all (<see cref="Cutout.OverAll"/>).
        /// </summary>
        public Vector4 Veil { get; set; }

        /// <summary>
        /// Whether the veil's colour is added to the picture, which then only gets brighter, instead of covering it.
        /// </summary>
        public bool IsVeilAdded { get; set; }

        /// <summary>
        /// How high the black bars are above and below the level, on a screen that is 480 high; 0 for none. They are
        /// over the level and under all other <see cref="Cutouts"/>, and Play adds them there.
        /// </summary>
        public float BarHeight { get; set; }

        /// <summary>How much a quake raises the waves of water; 0 for not at all.</summary>
        public float WaterSwell { get; set; }

        /// <summary>
        /// How much brighter the finished picture is shown than it is drawn: 1 leaves it as it is, and more is
        /// brighter. The player sets it.
        /// </summary>
        public float Gamma { get; set; } = 1f;

        /// <summary>
        /// Who is not drawn in this picture, such as the one out of whose eyes it is seen; null for nobody. For all
        /// others there is <see cref="Look.IsHidden"/>, which hides from every picture.
        /// </summary>
        public Entity Unseen { get; set; }

        /// <summary>
        /// Who stands so near to the eye that they would fill this picture: each is seen through as if their
        /// <see cref="Look.Blend"/> was <see cref="Models.Blend.Mixes"/> and their <see cref="Look.Alpha"/> 0.1. Empty
        /// for nobody, and never null.
        /// </summary>
        public IReadOnlyList<Entity> Near { get; set; } = Array.Empty<Entity>();

        /// <summary>
        /// What floats in the level, such as smoke, sparks and beams. <see cref="Patch.At"/> says when each is drawn,
        /// and where that is the same it is after those before it. Play empties it for each frame, and whoever shows
        /// something adds to it.
        /// </summary>
        public List<Patch> Patches { get; } = new List<Patch>();

        /// <summary>The pointer that floats in the level; null for none in this picture.</summary>
        public FloatingPointer Pointer { get; set; }

        /// <summary>
        /// What lies over the level, such as windows and menus: each over those before it. Never null.
        /// </summary>
        public IReadOnlyList<Cutout> Cutouts { get; set; } = Array.Empty<Cutout>();

        /// <summary>
        /// A large picture that is not seen yet and will be wanted for <see cref="Cutouts"/>; null for none. It is brought
        /// to the graphics card in this frame, so that no later one has to do that with several. Each is here for one
        /// frame.
        /// </summary>
        public Picture Soon { get; set; }
    }

    /// <summary>A place to look from, in map space.</summary>
    public readonly struct Eye
    {
        /// <param name="angles">Pitch, yaw and roll in degrees; a positive pitch looks down.</param>
        /// <param name="fieldOfView">In degrees, from side to side of a picture of 4 by 3.</param>
        /// <param name="isInSpace">Whether it looks through open space.</param>
        public Eye(Vector3 place, Vector3 angles, float fieldOfView, bool isInSpace = false)
        {
            Place = place;
            Angles = angles;
            FieldOfView = fieldOfView;
            IsInSpace = isInSpace;
        }

        public Vector3 Place { get; }

        public Vector3 Angles { get; }

        public float FieldOfView { get; }

        /// <summary>
        /// Whether it looks through open space. For the player who has chosen that, a wide window then shows no more at
        /// its sides than a picture of 4 by 3 does, and less above and below.
        /// </summary>
        public bool IsInSpace { get; }
    }
}
