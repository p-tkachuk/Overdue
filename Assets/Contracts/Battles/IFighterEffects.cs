using System.Collections.Generic;
using Overdue.Parties;

namespace Overdue.Battles
{
    /// <summary>
    /// What is on the fighters, and how the battle's time goes by for them: effects work and run out, and gauges and
    /// bouge fill. Asked by the running battle, by the deeds and by the screen.
    /// </summary>
    public interface IFighterEffects
    {
        /// <summary>
        /// Lets effects work on somebody, one after the other. Some do their work at once, a cure takes another one
        /// away, and the rest are on him from now on.
        /// </summary>
        /// <param name="lasts">
        /// True for what comes from a thing, worn or used, and for what is his own nature: that stays until it is taken
        /// off, and does not work again and again. False for all that is done to him in any other way.
        /// </param>
        /// <returns>
        /// Those that count as done, in their order and as they were given: the number that is shown for a thing goes
        /// by them, and so does <see cref="HarmOf"/>. Empty for none.
        /// </returns>
        IReadOnlyList<Effect> Put(Fighter on, IReadOnlyList<Effect> effects, bool lasts);

        /// <summary>Takes away all of a name that are on somebody, also those that last.</summary>
        /// <param name="effect">In small letters.</param>
        void TakeOff(Fighter from, string effect);

        /// <summary>How much harm a spell does by what <see cref="Put"/> has given back for it.</summary>
        float HarmOf(IReadOnlyList<Effect> effects);

        /// <summary>Whether a thing or a skill would do something for somebody now.</summary>
        bool IsOfUse(Fighter on, GameRecord thing);

        /// <summary>
        /// Everybody in <see cref="Battle.Fighters"/> gets his first gauge, partly by chance, and the party its first
        /// bouge. Asked once for each battle, before any of its time goes by.
        /// </summary>
        void Begin(Battle battle, Surprise surprise);

        /// <summary>The same for one who comes later; it changes the gauges of others too.</summary>
        /// <param name="newcomer">He is in <see cref="Battle.Fighters"/> already.</param>
        void Join(Battle battle, Fighter newcomer);

        /// <summary>
        /// Takes from the living of the party what bouge is above the most that each can have, as a dialog can give
        /// anybody any amount. Asked by the running battle once a frame before <see cref="Advance"/>, also while
        /// <see cref="Battle.IsStill"/>.
        /// </summary>
        void LimitBouge(Battle battle);

        /// <summary>
        /// Some of the battle's time goes by for everybody in it. Asked by the running battle once a frame, unless
        /// <see cref="Battle.IsStill"/>. The gauge of a dead one stays as it was, and can be full: whoever goes by a
        /// gauge asks first whether he is alive.
        /// </summary>
        /// <param name="ticks">Gets what effects have done in it that has to be shown, in its order.</param>
        void Advance(Battle battle, float seconds, IList<EffectTick> ticks);

        /// <summary>Makes somebody ready who has lost his turn through no fault of his.</summary>
        void MakeReady(Fighter fighter);

        /// <summary>
        /// Lets a gauge's whole time go by at once for somebody who is alive, as he is to have another turn. Asked
        /// after his turn has emptied it.
        /// </summary>
        void GoAgain(Fighter fighter);
    }

    /// <summary>Who has surprised whom as a battle begins.</summary>
    public enum Surprise
    {
        None,

        /// <summary>The party has come upon the others.</summary>
        ByParty,

        /// <summary>The enemies have come upon the party.</summary>
        ByEnemies,
    }

    /// <summary>An effect has worked on somebody and has hurt him.</summary>
    public readonly struct EffectTick
    {
        public EffectTick(Fighter on, string effect, int damage)
        {
            On = on;
            Effect = effect;
            Damage = damage;
        }

        public Fighter On { get; }

        public string Effect { get; }

        /// <summary>The number that is shown. It can be 0.</summary>
        public int Damage { get; }
    }
}
