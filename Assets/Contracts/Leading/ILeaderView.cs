using System.Collections.Generic;
using Overdue.Holding;
using Overdue.Levels;
using Overdue.Showing;

namespace Overdue.Leading
{
    /// <summary>
    /// Where the leader is seen from while the player walks him: from behind, or out of his own eyes. Kept by the part
    /// Leader, one for the program; asked by Play, and by the parts that take the view and give it back.
    /// </summary>
    public interface ILeaderView
    {
        /// <summary>The angle of view that this view and that of a talk share.</summary>
        ILens Lens { get; }

        /// <summary>
        /// Takes up a level, one just made or one of a save. Who leads in it may change later, and there may be nobody.
        /// From here on <see cref="Views"/> says where he is seen from.
        /// </summary>
        ILeaderViewRun Enter(Level level);
    }

    /// <summary>The view of the leader in one level. It is dropped with the level.</summary>
    public interface ILeaderViewRun
    {
        /// <summary>
        /// Which way the player looks, in degrees: the yaw that the next frame's walk goes by. While somebody else has
        /// the view it is the way the leader faces.
        /// </summary>
        float Yaw { get; }

        /// <summary>
        /// Whether the player sees through the eyes of the leader, as when he takes photographs, and not him from
        /// behind. A level begins with false.
        /// </summary>
        bool IsFromHisEyes { get; set; }

        /// <summary>
        /// Who is so near to this view that he would fill the picture: he is drawn a tenth as strong, as long as it is
        /// this view that is shown. The leader can be among them. The next frame changes the list.
        /// </summary>
        IReadOnlyList<Entity> Near { get; }

        /// <summary>
        /// Whom this view does not show, as it looks out of his eyes: the leader, or null when he is seen from behind.
        /// It counts, like <see cref="Near"/>, as long as it is this view that is shown. Whether he is hidden from
        /// everybody, as his <see cref="Look.IsHidden"/> says, is for others to decide.
        /// </summary>
        Entity Unseen { get; }

        /// <summary>
        /// One frame, of the clock's length: turns by the mouse, and writes into <see cref="Views"/>, for
        /// <see cref="Holder.Walking"/>, where he is seen from. Asked once a frame, after the leader's walk, also while
        /// somebody else has the view; and once more by the view of a talk that gives it back while he is free.
        /// </summary>
        /// <param name="isLed">What the walk says of this frame: whether he goes by the keys.</param>
        void Frame(bool isLed);

        /// <summary>Turns the look to the way he faces, and level. It does nothing out of his own eyes.</summary>
        void Center();

        /// <summary>
        /// Takes the view at once to where it is on its way to, and writes that into <see cref="Views"/>: for a scene
        /// that glides back to it, and for a story that has put him elsewhere.
        /// </summary>
        void Zip();
    }

    /// <summary>
    /// How wide the view is, measured across a picture whose sides are as 4 to 3. What one who has the view sets stays
    /// for the next, until a level is entered.
    /// </summary>
    public interface ILens
    {
        /// <summary>The angle in this frame, in degrees; 90 as usual.</summary>
        float Angle { get; }

        /// <summary>Goes to another angle, in no time or in some of the game's.</summary>
        /// <param name="isSmooth">Whether it goes slowly at both ends, and not evenly.</param>
        void Set(float angle, float seconds = 0f, bool isSmooth = false);
    }
}
