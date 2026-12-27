using System.Collections.Generic;
using Overdue.Levels;
using Overdue.Parties;
using Overdue.Stories;

namespace Overdue.Battles
{
    /// <summary>
    /// Somebody in a battle: one of the party, a friend who helps it, or an enemy. Made by <see cref="IFighters"/>.
    /// </summary>
    public sealed class Fighter
    {
        /// <param name="member">For one of the party his record in the story, else one made for this battle.</param>
        /// <param name="number">What <see cref="Number"/> says.</param>
        /// <param name="block">What <see cref="Block"/> says.</param>
        public Fighter(Member member, GameRecord record, Side side, int number, Block block)
        {
            Member = member;
            Record = record;
            Side = side;
            Number = number;
            Block = block;
        }

        /// <summary>
        /// His health, NRG, bouge, shields, level and attributes. It is the one place for them, also of a monster, and
        /// dialogs read and change those of the party there while the battle goes on.
        /// </summary>
        public Member Member { get; }

        /// <summary>His record in the game's data.</summary>
        public GameRecord Record { get; }

        public Side Side { get; }

        /// <summary>By which dialogs and tactics know him: the one of his block, or one that nobody else has.</summary>
        public int Number { get; }

        /// <summary>The block of the layout that brought him; null for the party, and for one who came later.</summary>
        public Block Block { get; }

        /// <summary>
        /// Where he stands, or where he is going; nobody else can go there. Null for one who has given it up. Written
        /// by the running battle and by the deeds.
        /// </summary>
        public Spot Spot { get; set; }

        /// <summary>
        /// Who he is in the level. Its class names the scripts of what he does. Null before he is brought there.
        /// Written by <see cref="IStage"/>, and by the deeds for one whom a script makes.
        /// </summary>
        public Entity Body { get; set; }

        /// <summary>
        /// What is on him, in the order in which it came. Written by <see cref="IFighterEffects"/>, and by
        /// <see cref="IFighters"/> as he is made.
        /// </summary>
        public IList<EffectOn> Effects { get; } = new List<EffectOn>();

        /// <summary>
        /// How near he is to his next turn: from 0 to 1, where he is ready. Written by <see cref="IFighterEffects"/>,
        /// and put to 0 by the running battle.
        /// </summary>
        public float Gauge { get; set; }

        /// <summary>
        /// For how many seconds of the battle's time he has been dead. They count for him at once when he is alive
        /// again. Written by <see cref="IFighterEffects"/>, and put to 0 by whoever brings him back in a way by which
        /// they do not count.
        /// </summary>
        public float SecondsDead { get; set; }

        /// <summary>
        /// The health that his bar goes to. It is his health at the time when the player was last told, as a blow does
        /// its harm before it is seen. Written by <see cref="IFighters"/> as he is made, then by
        /// <see cref="Battle.TellBars"/>.
        /// </summary>
        public float ToldHealth { get; set; }

        /// <summary>The same for NRG. Bouge is always shown as it is.</summary>
        public float ToldNrg { get; set; }

        /// <summary>
        /// Whether the battle has taken note of his death: his turns are gone, and it is shown or was. Written by the
        /// running battle. An item that brings him back to life takes it back, and nothing else does: with a battle
        /// skill he is alive again and still has it. Then he counts as dead when it is asked whether the party has
        /// lost, and when he dies again nobody takes note of it.
        /// </summary>
        public bool HasFallen { get; set; }

        public bool IsDead => Member.Health <= 0f;

        /// <summary>Whether he is on the side of the party.</summary>
        public bool IsFriend => Side != Side.Enemy;
    }

    public enum Side
    {
        /// <summary>One of the party, for whom the player chooses.</summary>
        Party,

        /// <summary>He helps the party and chooses for himself.</summary>
        Friend,

        Enemy,
    }

    /// <summary>An effect that is on somebody.</summary>
    public sealed class EffectOn
    {
        /// <param name="lasts">Whether it is there as long as what it comes from: his gear, or his own nature.</param>
        public EffectOn(string name, float amount, bool lasts)
        {
            Name = name;
            Amount = amount;
            Lasts = lasts;
        }

        /// <summary>In small letters, as <see cref="Effect.Name"/>.</summary>
        public string Name { get; }

        public float Amount { get; set; }

        public bool Lasts { get; }

        /// <summary>
        /// For how many seconds of the battle's time it is still there. Means nothing for one that lasts.
        /// </summary>
        public float Left { get; set; }

        /// <summary>
        /// In how many of these seconds it works the next time. Means nothing for one that just is there.
        /// </summary>
        public float UntilNext { get; set; }
    }
}
