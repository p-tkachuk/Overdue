using System.Collections.Generic;
using Overdue.Parties;
using Overdue.Stories;

namespace Overdue.Battles
{
    /// <summary>
    /// Makes fighters of members and of monsters, and says what one leaves who is beaten. Kept by the part Battles, one
    /// for the program; asked by the running battle.
    /// </summary>
    public interface IFighters
    {
        /// <summary>
        /// One of the party, ready for a battle: his gear's effects are on him, and his shields are up as far as his
        /// shield cell pays for them.
        /// </summary>
        /// <param name="number">By which he is known in the battle.</param>
        /// <returns>Null when the game's data has no record of him.</returns>
        Fighter Of(Member member, int number);

        /// <summary>A monster or a friend, as strong as its record says for the level of the story.</summary>
        /// <param name="number">By which he is known in the battle.</param>
        /// <param name="block">Null for one who comes later.</param>
        Fighter Of(GameRecord record, LevelWorth worth, int number, Block block);

        /// <summary>
        /// One of the party is out of the battle, or it is over: what only battles know of is gone from his record. The
        /// harm that he has taken stays, but nobody comes out of a battle dead. Asked once for each.
        /// </summary>
        void Release(Fighter fighter);

        /// <summary>
        /// Adds to <see cref="Battle.Booty"/> what an enemy leaves. Chance plays a part, so it is asked once for each.
        /// </summary>
        void Reward(Story story, Battle battle, Fighter beaten);

        /// <summary>
        /// The party gets the booty, after <see cref="Release"/> for each of them: the money and the things however the
        /// battle has ended, the experience only when it is won.
        /// </summary>
        void Share(Story story, Battle battle, Outcome outcome);
    }

    /// <summary>
    /// What a blow does. Kept by the part Battles, one for the program; asked by the deeds.
    /// </summary>
    public interface IBlows
    {
        /// <summary>How likely a blow lands as things stand, from 0 to 1. Changes nothing. For tests.</summary>
        float Chance(Story story, Fighter by, Fighter at, Blow blow);

        /// <summary>
        /// Throws the dice for a blow. Nobody's health changes, but the effect that makes somebody reel comes with it
        /// or goes with it, as that is part of the odds.
        /// </summary>
        BlowResult Strike(Story story, Fighter by, Fighter at, Blow blow);

        /// <summary>
        /// What another blow that lands would do; the dice are thrown for it. How strong the effects are that a blow
        /// puts on somebody goes by this. Changes nothing.
        /// </summary>
        float Damage(Story story, Fighter by, Fighter at, Blow blow);

        /// <summary>Takes health away, at most all that is there.</summary>
        /// <param name="damage">Never below 0.</param>
        void Hurt(Fighter who, float damage);

        /// <summary>
        /// By what the difficulty of the game multiplies the harm that this fighter does: 1 as usual. It is for spells,
        /// see <c>ISpells.EffectsOn</c>; a blow has it in it.
        /// </summary>
        float FactorOf(Story story, Fighter by);
    }

    /// <summary>With what somebody strikes. Nobody changes it.</summary>
    public sealed class Blow
    {
        /// <param name="effects">What it carries; empty for a plain blow.</param>
        public Blow(IReadOnlyList<Effect> effects, float chanceFactor = 1f, float damageFactor = 1f)
        {
            Effects = effects;
            ChanceFactor = chanceFactor;
            DamageFactor = damageFactor;
        }

        public IReadOnlyList<Effect> Effects { get; }

        /// <summary>By which its chance to land is multiplied. A battle skill can have one.</summary>
        public float ChanceFactor { get; }

        /// <summary>The same for the harm that it does.</summary>
        public float DamageFactor { get; }
    }

    /// <summary>How a blow went.</summary>
    public readonly struct BlowResult
    {
        public BlowResult(bool hasLanded, int damage)
        {
            HasLanded = hasLanded;
            Damage = damage;
        }

        /// <summary>Whether it has reached him. Effects come only with one that has.</summary>
        public bool HasLanded { get; }

        /// <summary>
        /// The health that it takes; 0 for one that has not landed, that is not meant to hurt, or that cannot.
        /// </summary>
        public int Damage { get; }
    }
}
