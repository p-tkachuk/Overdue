using System;
using Overdue.Dialogs;
using Overdue.Stories;

namespace Overdue.Battles
{
    /// <summary>
    /// What fighters do, and how it is shown: what comes of a deed is worked out and has happened as it begins, and a
    /// script shows it then. Kept by the part Battles, one for the program; asked by the running battle.
    /// </summary>
    public interface IDeeds
    {
        /// <summary>
        /// A battle begins, and all that is asked here until the next one is about it. From now on until
        /// <see cref="End"/> the scripts of scenes are told of it (<see cref="Scenes.IScenes.Fight"/>), so it is asked
        /// before anything of the opening is played.
        /// </summary>
        /// <param name="dialogs">Those of the story, whose variables and entries a deed can use.</param>
        void Begin(Story story, Battle battle, ICourse course, IDialogsRun dialogs);

        /// <summary>Somebody does what was chosen for him.</summary>
        /// <param name="turn">Any but <see cref="Deed.Own"/> and <see cref="Deed.Mystech"/>.</param>
        /// <param name="then">
        /// Is run once, when it is over: when its script has ended and all it did was shown. Also at once, when nothing
        /// comes of it. Not for a step: that ends with <see cref="ICourse.EndStep"/>, which is asked here when he has
        /// arrived, or by the entry of the dialogs that the way has.
        /// </param>
        void Do(Turn turn, Action then);

        /// <summary>Somebody makes a move of his tactics.</summary>
        /// <param name="then">As for a turn.</param>
        void Do(Fighter who, Move move, Action then);

        /// <summary>
        /// Shows somebody's death. That is all it does: his body, his spot and the entries of the dialogs are for who
        /// asks.
        /// </summary>
        /// <param name="then">
        /// Is run once, when the script has ended, or at once for one who has none. He is still in the level.
        /// </param>
        void Fall(Fighter who, Action then);

        /// <summary>
        /// Somebody comes into the battle by a script, which makes his <see cref="Fighter.Body"/> or shows how he
        /// comes.
        /// </summary>
        /// <param name="then">Is run once, when the script has ended, or at once if it cannot be played.</param>
        void Bring(Fighter who, string script, Action then);

        /// <summary>
        /// One tick, in which what spreads goes on and shows the numbers of those whom it has come to.
        /// </summary>
        void Tick();

        /// <summary>
        /// The player does not want to look at somebody any longer whom a skill has laid open. That skill is over then.
        /// </summary>
        /// <returns>False when nobody is looked at, and nothing happens.</returns>
        bool EndLook();

        /// <summary>
        /// The battle is decided: the scenes that still play stop, and what plays beside the game goes on to its end.
        /// No "then" is run any more. Scripts are still told of the battle, as its end is shown by some.
        /// </summary>
        void Stop();

        /// <summary>The battle is over, and nobody is told of it any more.</summary>
        void End();
    }

    /// <summary>
    /// The spells that fighters cast with MysTech, and what is seen of the effects that are on somebody. What comes of
    /// a spell has happened as it begins, as with <see cref="IDeeds"/>. Asked by the running battle.
    /// </summary>
    public interface IBattleSpells
    {
        /// <summary>A battle begins, and all that is asked here until the next one is about it.</summary>
        void Begin(Battle battle);

        /// <summary>Somebody casts what was chosen for him.</summary>
        /// <param name="turn">With <see cref="Deed.Mystech"/>.</param>
        /// <param name="then">Is run once, when all of it was shown, or at once when nothing comes of it.</param>
        void Cast(Turn turn, Action then);

        /// <summary>Shows an effect that has worked. The battle's time stops meanwhile.</summary>
        void Show(EffectTick tick);

        /// <summary>
        /// One tick: who has something on him that is seen all the time shows it, but not while he is in
        /// <see cref="Battle.Busy"/> or is <see cref="Battle.Choosing"/>.
        /// </summary>
        void Tick();

        /// <summary>As with <see cref="IDeeds.Stop"/>.</summary>
        void Stop();
    }
}
