using System.Numerics;
using Overdue.Animations;
using Overdue.Levels;
using Overdue.Showing;

namespace Overdue.Sounds
{
    /// <summary>
    /// All that is heard: the level's own sounds, which come from its record, and those that somebody asks for. Kept by
    /// the part Sounds, one for the program, as music and the sounds of menus go on without a level. It writes into
    /// <see cref="Heard"/>, from which Unity's side plays. Asked from the thread that the level runs on.
    /// </summary>
    public interface ISounds
    {
        /// <summary>
        /// Has the sounds read that a level will need. It may be asked from another thread, while the level is made and
        /// nobody else has it.
        /// </summary>
        void Ahead(Level level);

        /// <summary>Has a sound read that somebody will ask for soon. May be asked from any thread.</summary>
        void Ahead(string name);

        /// <summary>
        /// Whether <see cref="Play"/> can begin this sound without waiting for its file, or knows that there is none.
        /// </summary>
        bool IsRead(string name);

        /// <summary>Takes up a level. What it is heard with by itself begins with the next frame.</summary>
        void Enter(Level level, IAnimationsRun animations);

        /// <summary>Ends all but the music, and lets go of the level. Without one it does the same.</summary>
        void Leave();

        /// <summary>
        /// One frame, also when there is no level. Asked by Play after all have moved and the view is chosen.
        /// </summary>
        /// <param name="ear">Where it is heard from: the eye of the picture.</param>
        /// <param name="isEarThere">
        /// False in the frame in which a level comes in, as nobody has looked at it yet. What is heard at somebody or at
        /// a place then waits for the next frame.
        /// </param>
        void Frame(in Eye ear, Halt halt, bool isEarThere = true);

        /// <summary>
        /// Begins a sound, which is heard from the next frame on. While a shut passage lies between the ear and
        /// somebody, what he is to be heard with on a channel, or with only its name, waits until it is open, and the
        /// last of it is heard then. So it is too while somebody whom the game has heard only in sight is out of it.
        /// Of these sounds of one source only the last is heard that was asked for before a frame, on whatever
        /// channel, and only the last goes on when he is heard again. One at a place of which nothing comes as far as
        /// the ear is not heard at all, or begins anew when it is near enough if it is looped. With an empty name
        /// nothing begins, but it takes the place of others as a sound does: so somebody is made silent on a channel.
        /// </summary>
        /// <returns>A number for it that no other sound gets; 0 when there is no such sound.</returns>
        int Play(in SoundCue cue);

        /// <summary>Whether a sound has begun and not ended. It is so too while nobody can hear it.</summary>
        bool IsHeard(int number);

        /// <summary>
        /// Whether a sound has not ended and waits to be heard: it was asked for since the last frame, or its source is
        /// shut off. Of what somebody is heard with on his channels the next one that is asked for is heard then, and
        /// not this one. It is not so for a loop that is only too far away, which begins again by itself.
        /// </summary>
        bool IsUnheard(int number);

        /// <summary>
        /// The sound that was asked for on somebody's channel and has not ended; 0 for none.
        /// </summary>
        int Find(Entity source, int channel);

        /// <summary>The first of the sounds heard everywhere that was asked for by this name; 0 for none.</summary>
        int Find(string name);

        /// <summary>Ends a sound: at once, or evenly within some seconds. A number of none does nothing.</summary>
        void End(int number, float seconds = 0f);

        /// <summary>
        /// Has a looped sound end when it next comes to its end, in place of beginning again. One that is too far away
        /// is heard once more when it is near enough, and one whose source is shut off ends at once. A number of none,
        /// or of one that is not looped, does nothing.
        /// </summary>
        void LetEnd(int number);

        /// <summary>The same for all that were asked for by this name, wherever they are heard from.</summary>
        void End(string name, float seconds = 0f);

        /// <summary>
        /// Ends at once all that was asked for at somebody. What he hums stands in his record, and stays.
        /// </summary>
        void End(Entity source);

        /// <summary>Ends at once all that was asked for, but not the music.</summary>
        void EndAll();

        /// <summary>
        /// Gives a sound another volume in place of its own: one at once, from there evenly another, which it keeps, also
        /// while it is too far away. Once its source is shut off it has its own again, and cannot be given another.
        /// </summary>
        void Fade(int number, float from, float to, float seconds);

        /// <summary>
        /// The same for how fast it runs, and so how high it is; 1 is as it was recorded. That it loses when it is too
        /// far away as well, unless it is still on its way from one to the other when it is near again.
        /// </summary>
        void Bend(int number, float from, float to, float seconds);

        /// <summary>Takes a sound to another place that was asked for at a place.</summary>
        void Move(int number, Vector3 place);

        /// <summary>Makes everything softer, evenly down to a share of what it is, or back up to 1.</summary>
        void Dim(float share, float seconds);
    }

    /// <summary>What stands still, so that it is not heard and goes on later from where it was.</summary>
    public enum Halt
    {
        Nothing,

        /// <summary>
        /// What had begun when this was first said, but not the music; what begins after that is heard, such as the
        /// sounds of a menu.
        /// </summary>
        Game,

        /// <summary>Everything.</summary>
        All,
    }
}
