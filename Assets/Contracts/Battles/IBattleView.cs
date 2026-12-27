using System.Numerics;
using Overdue.Showing;

namespace Overdue.Battles
{
    /// <summary>
    /// From where a battle is seen: from the side of an upright cylinder around its middle, turning slowly to what
    /// matters. One for the program. Asked by the running battle, by the deeds, by the screen and by the commands of a
    /// battle. It writes <see cref="Views"/> for <see cref="Holding.Holder.Battle"/>, and takes and gives back nothing:
    /// that is for who begins and ends it.
    /// </summary>
    public interface IBattleView
    {
        /// <summary>
        /// Goes on from another view, as the opening of a battle has ended. Until then, and after <see cref="End"/>,
        /// only <see cref="KeepWithin"/> does anything.
        /// </summary>
        /// <param name="from">The view that would be shown now without scenes, from which it glides.</param>
        void Begin(Battle battle, in Eye from);

        /// <summary>Goes to the side of a spot, as somebody there is asked what he does.</summary>
        void LookFrom(Spot spot);

        /// <summary>Turns to a spot.</summary>
        /// <param name="isHit">
        /// Whether somebody there is struck; then what the spot's block says of the view counts too.
        /// </param>
        void LookAt(Spot spot, bool isHit = false);

        /// <summary>Stays at its side, and looks at nothing special any more.</summary>
        void LetGo();

        /// <summary>
        /// A scene that is over begins to glide to this view: it looks from and at nothing any more, is at once where
        /// it is to be, and stands still there until no scene has the view.
        /// </summary>
        void AwaitGlide();

        /// <summary>One frame. While a scene has the view this one is not seen, but follows it.</summary>
        /// <param name="seconds">Of the clock, which a turn does not stop.</param>
        void Frame(float seconds);

        /// <summary>
        /// Keeps it within a part of the circle, in degrees: from one yaw on, so much further. That stays so after the
        /// battle, until it is asked again.
        /// </summary>
        void KeepWithin(float yaw, float width);

        /// <summary>Moves the middle, as a battle goes on elsewhere.</summary>
        void Move(Vector3 way);

        /// <summary>The battle is over. What it wrote last into the views stays there.</summary>
        void End();
    }
}
