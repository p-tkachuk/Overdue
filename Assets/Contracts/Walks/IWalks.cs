using Overdue.Levels;
using Overdue.Movers;

namespace Overdue.Walks
{
    /// <summary>
    /// How those walk whom ticks move: along the paths of a map, or where a dialog, a talk or a battle sends them. Kept
    /// by the part Walks, one for the program; asked by Play.
    /// </summary>
    public interface IWalks
    {
        /// <summary>
        /// Takes up a level, one just made or one of a save. Who has a path in it is put where he begins, has a
        /// <see cref="WalkState"/> then and is taken by <see cref="Driver.Walk"/>. Nobody has walked yet.
        /// </summary>
        /// <param name="movers">The movers of the same level, which are told what the walkers use and touch.</param>
        IWalksRun Enter(Level level, IMoversRun movers);
    }

    /// <summary>
    /// The walkers of one level. It is dropped with the level. Whoever is given something to do has a
    /// <see cref="WalkState"/> then, and is taken by <see cref="Driver.Walk"/> until nothing is left for him to do.
    /// <para>
    /// The leader does what he was given only while somebody has him (<see cref="Holding.Things.Leader"/>). When he is
    /// let go of before he is done, the player moves him, and all of it waits, also whoever waits for him to be done. When
    /// somebody has him again it goes on: a wait whose time is over meanwhile ends in that tick, and an errand begins
    /// from where he is then. When nobody has him for ten seconds it counts as done, so that a script goes on.
    /// </para>
    /// </summary>
    public interface IWalksRun
    {
        /// <summary>
        /// One tick of somebody whom <see cref="Driver.Walk"/> drives. Asked for each of them once in every tick, in
        /// the order of their numbers, after <see cref="Level.Ticks"/> has gone up. A battle, which drives its fighters
        /// itself, asks this for those that it has sent somewhere. Before the first tick of a level Orders asks it once
        /// for each who begins to follow somebody there, so that he stands in his place from the beginning.
        /// </summary>
        void Tick(Entity who);

        /// <summary>
        /// The leader has run into somebody or something: who can walk gets out of his way a little. Asked by Play in
        /// every frame for each that the leader's walk has met, whoever drives it.
        /// </summary>
        /// <param name="met">Anything in the level.</param>
        /// <param name="by">Who has run into it.</param>
        void Push(Entity met, Entity by);

        /// <summary>
        /// Sends somebody to a place or after somebody, in place of the errand that he is on. What he did before, such
        /// as his path, goes on when he has done it.
        /// </summary>
        /// <param name="who">Anybody, the leader too.</param>
        /// <param name="errand">Made for this; it is his from now on.</param>
        /// <param name="isAtOnce">Whether that ends his wait; otherwise he goes when it is over.</param>
        void Send(Entity who, Errand errand, bool isAtOnce = true);

        /// <summary>
        /// Sends somebody to a corner of a path, in place of the path and of the errand that he is on. He goes on from
        /// there as those do who walk by themselves, also if somebody had kept him; a wait comes first. A talk of his
        /// is over (<see cref="Entity.Talk"/>).
        /// </summary>
        /// <returns>Whether there is a corner of that name. If not, nothing has changed.</returns>
        bool SendAlong(Entity who, string corner);

        /// <summary>
        /// Has somebody stand for a while, in place of the wait that he is in. What he was doing goes on after it.
        /// </summary>
        /// <param name="seconds">
        /// Below 0 he stands as at the end of a path: for 5 seconds, and his path is over.
        /// </param>
        /// <param name="yaw">Where he turns to meanwhile, in degrees; null to stay as he is.</param>
        void Stand(Entity who, float seconds, float? yaw = null);

        /// <summary>
        /// Has somebody walk behind somebody else, on the way that one goes, until he is told otherwise. In his next
        /// tick he is put in his place there. The way behind somebody is kept for as long as anybody follows him;
        /// without one it is laid anew, straight behind him. When the two follow each other the other way round, they
        /// change places, and the way is that of the one who is in front now; this comes before others are told to
        /// follow him. A talk of his is over (<see cref="Entity.Talk"/>).
        /// <para>
        /// Behind a leader who goes by the player's keys he catches up only a little faster than that one goes, and stands
        /// while he stands. When the leader is walked or turned by something else, such as a dialog, and behind anybody
        /// who is not the leader, he is in his place at once, however far it is. A turn counts also when the leader faces
        /// that way already.
        /// </para>
        /// </summary>
        /// <param name="whom">Null: he follows nobody any more.</param>
        /// <param name="distance">
        /// How far behind along the way, in units: the second one twice as far as the first.
        /// </param>
        void Follow(Entity who, Entity whom, float distance);

        /// <summary>Ends all that somebody is doing. He stands where he is, and nothing of it counts as done.</summary>
        void Stop(Entity who);

        /// <summary>
        /// Turns somebody by as much as people turn in a tick, the shorter way round. For who drives him, such as a
        /// talk; it needs no <see cref="WalkState"/>.
        /// </summary>
        /// <returns>Whether he faces that way now.</returns>
        bool Turn(Entity who, float yaw);
    }
}
