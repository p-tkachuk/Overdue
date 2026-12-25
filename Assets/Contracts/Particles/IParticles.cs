using System.Collections.Generic;
using Overdue.Levels;
using Overdue.Showing;

namespace Overdue.Particles
{
    /// <summary>
    /// Smoke, sparks, rain and the like: all that streams or sprays out of the things of a level. Kept by the part
    /// Particles, one for the program; asked by Play, and by Scenes, Orders and Battles, which start and end some.
    /// Asked from the thread that the level runs on, but for <see cref="Ahead(Level)"/>.
    /// </summary>
    public interface IParticles
    {
        /// <summary>
        /// Has read what a level will need. It may be asked from another thread, while the level is made and nobody
        /// else has it.
        /// </summary>
        void Ahead(Level level);

        /// <summary>Has read what somebody will ask for soon.</summary>
        /// <param name="script">As in <see cref="Plume.Script"/>.</param>
        void Ahead(string script);

        /// <summary>
        /// Takes up a level. An entity whose <see cref="Entity.Plumes"/> are null gets those that its words name, and so
        /// does one that is made later. Of the level before nothing is left.
        /// </summary>
        void Enter(Level level);

        /// <summary>Lets go of the level, and of all that flies in it. Without one it does nothing.</summary>
        void Leave();

        /// <summary>
        /// One frame of the clock. Asked by Play when all have moved, their models show what they show, and the view is
        /// chosen.
        /// </summary>
        /// <param name="patches">Gets what is to be seen; what it holds already stays.</param>
        void Frame(in Eye eye, ICollection<Patch> patches);

        /// <summary>
        /// Something streams out of an entity from now on, beside what does already. It goes into the entity's
        /// <see cref="Entity.Plumes"/>.
        /// </summary>
        void Start(Entity entity, Plume plume);

        /// <summary>
        /// Ends the plumes of an entity that have a number, or with 0 all of them: nothing more comes out, and what
        /// flies goes on to its end.
        /// </summary>
        void Stop(Entity entity, int number = 0);

        /// <summary>
        /// Lets time pass at once for the plumes of an entity that have a number, or with 0 for all of them.
        /// </summary>
        void Hurry(Entity entity, int number, float seconds);

        /// <summary>
        /// An entity sprays from now on, beside what it sprays already. No more than 15 such sprays are on one entity.
        /// </summary>
        /// <param name="name">Any, by which it can be ended.</param>
        /// <param name="digits">What it is like, as the game's data writes it.</param>
        void Spray(Entity entity, string name, string digits);

        /// <summary>
        /// Ends the first spray of an entity that has a name, in any case, or with null all that were asked for. What
        /// flies goes on to its end.
        /// </summary>
        void EndSpray(Entity entity, string name = null);
    }
}
