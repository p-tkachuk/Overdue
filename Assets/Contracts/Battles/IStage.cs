using System;
using System.Collections.Generic;
using Overdue.Walks;

namespace Overdue.Battles
{
    /// <summary>
    /// The fighters in the level: how they come into it, go to their spots, lie there dead and leave it. It moves and
    /// dresses <see cref="Fighter.Body"/> and decides nothing. Kept by the part Battles; asked by the running battle
    /// and by the deeds.
    /// </summary>
    public interface IStage
    {
        /// <summary>A battle begins, and all that is asked here until the next one is about it.</summary>
        /// <param name="walks">The walkers of its level, by which its fighters walk too.</param>
        void Begin(Battle battle, IWalksRun walks);

        /// <summary>
        /// Finds the body of somebody or makes it, and takes hold of it: one of the party is in the level already, one
        /// who waits in the map is taken from there, and else he is made where his block says. One who has a
        /// <see cref="Fighter.Body"/> already was made by a script, and gets down on his feet. Asked for those of a
        /// layout in its order, before <see cref="Arm"/>.
        /// </summary>
        /// <returns>Whether he is there. If not, he takes no part.</returns>
        bool Bring(Fighter who);

        /// <summary>
        /// He stops whatever he was doing and stands as one does in a battle: one of the party in his armour and with
        /// his weapon in hand, anybody else as if ready to jump. Asked once for each as the opening ends, and for one
        /// of the party who comes in for another; not for one whom a script has made.
        /// </summary>
        void Arm(Fighter who);

        /// <summary>
        /// Sends somebody to his spot for the first time. Not asked for one whom a script has made: he is there.
        /// </summary>
        /// <param name="then">Is run once, when he is there; for some that is before this returns.</param>
        void Arrive(Fighter who, Action then);

        /// <summary>
        /// Sends somebody from one spot to the one that he has now, where he turns to those he fights.
        /// </summary>
        /// <param name="then">Is run once, when he is there, or after some seconds if he does not come.</param>
        void Step(Fighter who, Action then);

        /// <summary>
        /// The turn of somebody is over: he stands on his spot again, if what he did has left him beside it.
        /// </summary>
        void GoBack(Fighter who);

        /// <summary>
        /// Those whose spots have changed without a step are put on them, all at once.
        /// </summary>
        void Settle(IReadOnlyList<Fighter> them);

        /// <summary>
        /// The death of somebody has been shown. One of the party stays there lying, and so does one whose record says
        /// so; anybody else is taken out of the level.
        /// </summary>
        /// <returns>Whether he still lies there.</returns>
        bool LeaveDead(Fighter who);

        /// <summary>One who was dead is alive again.</summary>
        void Raise(Fighter who);

        /// <summary>
        /// Somebody has left the battle. One of the party stays in the level as he was before it; anybody else is taken
        /// out, also one who would have stayed there dead.
        /// </summary>
        void Remove(Fighter who);

        /// <summary>
        /// One tick: those go on who are on their way. Asked in every tick of a battle, after
        /// <see cref="Levels.Level.Ticks"/> has gone up.
        /// </summary>
        void Tick();

        /// <summary>
        /// The battle is over: the spots are gone, the party looks as before, and the others are gone too but for those
        /// whose records say that they stay. The party lines up behind its leader when the running battle asks Orders
        /// for it.
        /// </summary>
        void End();
    }
}
