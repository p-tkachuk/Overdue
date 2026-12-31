using System.Collections.Generic;
using System.Numerics;
using Overdue.Levels;
using Overdue.Movers;

namespace Overdue.Leading
{
    /// <summary>
    /// The walk of the one who leads the party, as the player's keys move him. Kept by the part Leader, one for the
    /// program; asked by Play.
    /// </summary>
    public interface ILeaderWalk
    {
        /// <summary>
        /// Takes up a level, one just made or one of a save. Who leads in it may change later, and there may be nobody.
        /// </summary>
        /// <param name="movers">The movers of the same level, which are told what he touches.</param>
        ILeaderWalkRun Enter(Level level, IMoversRun movers);
    }

    /// <summary>The leader's walk in one level. It is dropped with the level.</summary>
    public interface ILeaderWalkRun
    {
        /// <summary>
        /// One frame, of the clock's length: he goes on, falls or stands, and what he touches is told to the movers.
        /// Asked once a frame, after the ticks of all others. When the keys have him go somewhere, he is animated by how
        /// he moves from then on, whatever he was asked to play (<see cref="Animation.Clear"/>). They turn him to where
        /// he goes, but not while somebody else has the view: then he goes to the side or backwards as he stands.
        /// </summary>
        /// <param name="yaw">Which way the player looks, in degrees: that is where "forward" is.</param>
        void Frame(float yaw);

        /// <summary>
        /// Something throws him, such as air that lifts him or a belt that he stands on: from the next frame on this is
        /// his speed, in units a second, whatever it was. Asked by Play for the movers, also from within
        /// <see cref="Frame"/> when he touches one, and again in every frame as long as he does.
        /// </summary>
        void Throw(Vector3 speed);

        /// <summary>
        /// Whether the player held a key in this frame that moves the leader, and it counted. While it is so, the view
        /// turns with the mouse and there is no pointer.
        /// </summary>
        bool IsLed { get; }

        /// <summary>
        /// Everybody and everything that stopped him in this frame, that he stands on, or that he is in, each once,
        /// in the order he met them. For those who give way when he runs into them.
        /// </summary>
        IReadOnlyList<Entity> Met { get; }
    }
}
