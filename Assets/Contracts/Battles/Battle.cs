using System.Collections.Generic;
using System.Linq;
using Overdue.Levels;
using Overdue.Parties;

namespace Overdue.Battles
{
    /// <summary>
    /// A battle as it stands now: the one record that all pieces of the part Battles go by. Made by the running battle
    /// (<see cref="IBattlesRun"/>) as one begins, and dropped with its end; there is one at most, and no save has it.
    /// Each member says who writes it. What follows from the facts is not kept beside them.
    /// </summary>
    public sealed class Battle
    {
        /// <param name="name">Such as "cellar1": the map, and the number of its layout.</param>
        public Battle(string name, Level level, BattleLayout layout)
        {
            Name = name;
            Level = level;
            Layout = layout;
        }

        public string Name { get; }

        public Level Level { get; }

        public BattleLayout Layout { get; }

        /// <summary>
        /// In the order of the layout. Written by <see cref="IField.Lay"/>, and then the same until the end.
        /// </summary>
        public IList<Spot> Spots { get; } = new List<Spot>();

        /// <summary>
        /// Everybody who is in it: first those of the layout, in its order, then the party, by where the spots on which
        /// they begin stand in <see cref="Spots"/>, then who came later. Whoever has left it is not here; somebody dead
        /// who still lies there is. Whom an enemy chooses goes by this order. Written by the running battle.
        /// </summary>
        public IList<Fighter> Fighters { get; } = new List<Fighter>();

        /// <summary>Written by the running battle.</summary>
        public Phase Phase { get; set; }

        /// <summary>
        /// Whose turn it is and what he does; null while nobody acts. When the turn is over it is still there, until
        /// the time goes on. Written by the running battle.
        /// </summary>
        public Turn Turn { get; set; }

        /// <summary>The turns that wait, the next one first. Written by the running battle.</summary>
        public IList<Turn> Waiting { get; } = new List<Turn>();

        /// <summary>
        /// The one of the party for whom the player is choosing; null for none. Written by the running battle.
        /// </summary>
        public Fighter Choosing { get; set; }

        /// <summary>
        /// Those at whom the player's choice is aimed for now, so that it can be seen in the level. Written by the
        /// screen; empty while nobody chooses.
        /// </summary>
        public IList<Fighter> AimedAt { get; } = new List<Fighter>();

        /// <summary>The spot to which it is aimed; null for none. Written by the screen.</summary>
        public Spot AimedSpot { get; set; }

        /// <summary>
        /// Whether the player is to say to which spot somebody steps. It stays so while he only looks at somebody
        /// meanwhile. Written by the player's choice in every frame.
        /// </summary>
        public bool IsStepping { get; set; }

        /// <summary>
        /// How often the player has clicked the command to step since his choosing has begun, which it does anew when
        /// the party changes; a key does not count. With each click the net of ways rises anew. Written by the
        /// player's choice, and put to 0 by its <see cref="IPlayersChoice.Begin"/>.
        /// </summary>
        public int StepClicks { get; set; }

        /// <summary>
        /// How often the battle's time was stopped and not let go on yet: by a turn, by the player's choice, by each
        /// effect that is being shown, by scripts and by dialogs. They all share this one number, so whoever lets the
        /// time go on once too often takes the stop of somebody else away. Written by who stops it; never below 0.
        /// </summary>
        public int Stops { get; set; }

        /// <summary>
        /// Whether the battle's time stands still: the gauges do not fill, effects neither work nor run out, and no
        /// turn begins. It does until all are in their places.
        /// </summary>
        public bool IsStill => Phase != Phase.Fighting || Stops > 0;

        /// <summary>
        /// What the player cannot choose now, as the dialogs of a battle say. Written by the commands of the battle.
        /// </summary>
        public ISet<Deed> Barred { get; } = new HashSet<Deed>();

        /// <summary>
        /// How many still have to fall whose end wins the battle: at 0 it is won. Below 0, as at first, it goes by all
        /// enemies. Written as the battle begins, by its course and by its commands.
        /// </summary>
        public int Bosses { get; set; } = -1;

        /// <summary>What the beaten have left so far. Written by <see cref="IFighters.Reward"/>.</summary>
        public Booty Booty { get; } = new Booty();

        /// <summary>
        /// Those on whom something is being shown now, by a deed or by an effect that works: what an effect of theirs
        /// shows all the time waits. Written by the deeds and the spells.
        /// </summary>
        public ISet<Fighter> Busy { get; } = new HashSet<Fighter>();

        /// <summary>
        /// Whom blows have reached besides the one at whom each was aimed, since the spells looked last. What an effect
        /// of theirs shows all the time is over with that, until something has to do with them again. Added by the
        /// deeds as the script of a blow ends, whether it has missed them or not; taken by the spells.
        /// </summary>
        public IList<Fighter> ReachedBeside { get; } = new List<Fighter>();

        /// <summary>
        /// The numbers of what has happened to somebody and is not shown yet, as the script of the deed has not come to
        /// it. Added by the deeds and the spells; the deeds take them over into <see cref="Rising"/> when it is time.
        /// </summary>
        public IList<Rising> ToRise { get; } = new List<Rising>();

        /// <summary>
        /// The numbers and words that rise from somebody, the oldest first. Added by whoever has something to show;
        /// moved on and taken away by <see cref="IBattleMarks"/>.
        /// </summary>
        public IList<Rising> Rising { get; } = new List<Rising>();

        /// <summary>
        /// What the line of help is still to say about what happened, the oldest first. Added by the running battle,
        /// by the deeds, by the spells and by the player's choice; taken by the screen.
        /// </summary>
        public Queue<string> News { get; } = new Queue<string>();

        /// <summary>Who has a spot, also when he is dead; null for nobody.</summary>
        public Fighter At(Spot spot) => Fighters.FirstOrDefault(one => one.Spot == spot);

        /// <summary>
        /// The bars may show how everybody is now: see <see cref="Fighter.ToldHealth"/>. Asked by whoever shows what a
        /// deed has done.
        /// </summary>
        public void TellBars()
        {
            foreach (Fighter one in Fighters)
            {
                one.ToldHealth = one.Member.Health;
                one.ToldNrg = one.Member.Nrg;
            }
        }

        /// <summary>The spot of a number; null for none.</summary>
        public Spot SpotOf(int number) => Spots.FirstOrDefault(one => one.Block.Number == number);
    }

    /// <summary>How far a battle has come.</summary>
    public enum Phase
    {
        /// <summary>What comes before it is shown, and it waits until somebody ends that.</summary>
        Opening,

        /// <summary>Everybody goes to his spot.</summary>
        Arriving,

        Fighting,

        /// <summary>It is decided, and its end is shown.</summary>
        Closing,
    }

    /// <summary>How a battle ended.</summary>
    public enum Outcome
    {
        Won,
        Lost,

        /// <summary>A dialog has ended it, and nobody has won.</summary>
        Ended,
    }

    /// <summary>What the party gets out of a battle.</summary>
    public sealed class Booty
    {
        /// <summary>For each of the party, not to be shared, when they win.</summary>
        public int Experience { get; set; }

        /// <summary>What each of the beaten has left, in the order in which they fell.</summary>
        public IList<Drop> Drops { get; } = new List<Drop>();

        public int Money => Drops.Sum(one => one.Money);

        /// <summary>
        /// The things, in the order in which they were left. A name is there more than once when several had it.
        /// </summary>
        public IEnumerable<DroppedThings> Things => Drops.SelectMany(one => one.Things);
    }

    /// <summary>What a <see cref="Rising"/> tells of. Its colour goes by that.</summary>
    public enum RisingKind
    {
        /// <summary>What he has lost by harm, and a word of a strike like "Miss".</summary>
        Harm,

        /// <summary>What helps him: health or NRG that somebody gives him, but for <see cref="NrgGiven"/>.</summary>
        Help,

        /// <summary>NRG that he gets by a battle skill for that, out of what another has.</summary>
        NrgGiven,

        /// <summary>NRG that a battle skill takes from him.</summary>
        NrgTaken,

        /// <summary>A word that says that nothing came of it.</summary>
        Nothing,
    }

    /// <summary>A number or a word that rises from somebody and fades.</summary>
    public sealed class Rising
    {
        public Rising(Fighter over, string text, RisingKind kind)
        {
            Over = over;
            Text = text;
            Kind = kind;
        }

        public Fighter Over { get; }

        public string Text { get; }

        public RisingKind Kind { get; }

        /// <summary>Seconds since it began.</summary>
        public float Age { get; set; }
    }
}
