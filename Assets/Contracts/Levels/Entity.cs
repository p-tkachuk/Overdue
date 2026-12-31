using System;
using System.Collections.Generic;
using System.Numerics;

namespace Overdue.Levels
{
    /// <summary>
    /// A character, a door, a trigger, a light, a thing: anything in the level. Only the level makes one. Who drives it
    /// writes where it stands; everybody else reads it.
    /// </summary>
    public sealed class Entity
    {
        private const string LOOPED_WORD = "default_anim";

        private readonly Level level;
        // From where to where it is drawn in the tick in which it was moved last. In the next one it is drawn from
        // there to where it stands, and after that it is drawn where it stands.
        private Vector3 placeBefore;
        private Vector3 anglesBefore;
        private Vector3 placeNext;
        private Vector3 anglesNext;
        private long movedAt;

        // The same for its scale. Whoever writes that of its look himself scales it at once.
        private Vector3 scaleBefore;
        private Vector3 scaledTo;
        private long scaledAt = -1;

        // Whether it was put anywhere yet.
        private bool isPlaced;

        // One bit for each driver that has taken it.
        private int takenBy;

        // Its own words, once one of them was changed. Until then it has those of who made it, whose they are.
        private Dictionary<string, string> ownWords;

        internal Entity(Level level, int number, IReadOnlyDictionary<string, string> words, EntityKind kind)
        {
            this.level = level;
            Number = number;
            Words = words;
            Kind = kind;
            if (words != null && words.TryGetValue(LOOPED_WORD, out string sequence))
            {
                Animation.TakeAsOwn(sequence);
            }
        }

        /// <summary>Its number, by which saves and dialogs know it.</summary>
        public int Number { get; }

        /// <summary>
        /// What the game's table says of its class; null for one that the table does not have, such as a door. It stays
        /// the same: who takes the lead of the party has an entity of his own (<see cref="Level.Leader"/>).
        /// </summary>
        public EntityKind Kind { get; set; }

        /// <summary>
        /// What the map writes about it, by keys in any case, and what its kind adds to that. A dialog can change it
        /// while the level runs, so who goes by a word reads it here when he needs it.
        /// </summary>
        public IReadOnlyDictionary<string, string> Words { get; private set; }

        public Vector3 Place { get; private set; }

        /// <summary>Pitch, yaw and roll in degrees; a positive pitch looks down.</summary>
        public Vector3 Angles { get; private set; }

        /// <summary>
        /// The yaw with which it came into the level, in whole degrees: somebody turns back there after a talk. It is
        /// that of the first <see cref="PutAt"/>, and Saves writes it for one of a save.
        /// </summary>
        public float HomeYaw { get; set; }

        /// <summary>
        /// Where it was drawn as the last tick came; until the next one it is drawn on its way from there to
        /// <see cref="PlaceNext"/>.
        /// </summary>
        public Vector3 PlaceBefore =>
            movedAt == level.Ticks ? placeBefore : movedAt == level.Ticks - 1 ? placeNext : Place;

        public Vector3 AnglesBefore =>
            movedAt == level.Ticks ? anglesBefore : movedAt == level.Ticks - 1 ? anglesNext : Angles;

        /// <summary>
        /// Where it is drawn as the next tick comes. That is where it stands, but for what was sent somewhere in this
        /// tick by <see cref="GlideTo"/>. Who draws it, or goes by how it is seen, asks for this and not for
        /// <see cref="Place"/>.
        /// </summary>
        public Vector3 PlaceNext => movedAt == level.Ticks ? placeNext : Place;

        public Vector3 AnglesNext => movedAt == level.Ticks ? anglesNext : Angles;

        /// <summary>
        /// The <see cref="Look.Scale"/> it had at the tick before; between two ticks it is drawn growing from that.
        /// </summary>
        public Vector3 ScaleBefore =>
            scaledAt == level.Ticks && scaledTo == Look.Scale ? scaleBefore : Look.Scale;

        /// <summary>The corners of its box around its place.</summary>
        public Vector3 Lowest { get; set; }

        public Vector3 Highest { get; set; }

        /// <summary>What meets who runs into it.</summary>
        public Stops Stops { get; set; }

        /// <summary>
        /// How fast it goes by itself, in units a second, without what carries it: for one who walks by frames, from
        /// one frame to the next. Written by who drives it. A save has it for the leader and for a flyer alone, and for
        /// the flyer only what a flight has given him: the last step of one who walks is not kept.
        /// </summary>
        public Vector3 Velocity { get; set; }

        /// <summary>Who drives it now.</summary>
        public Driver Driver
        {
            get
            {
                int driver = 0;
                for (int left = takenBy >> 1; left != 0; left >>= 1)
                {
                    driver++;
                }

                return (Driver)driver;
            }
        }

        /// <summary>
        /// Whether somebody has taken what was in it, such as out of a chest. It stays where it is, but there is no
        /// point in opening it again. Written by who takes that out.
        /// </summary>
        public bool IsEmpty { get; set; }

        /// <summary>
        /// The tick of the level (<see cref="Level.Ticks"/>) from which it can be harvested again, for a nest or a
        /// flower that rests; 0 for anything else. Written by the part Skills, and by Saves for one of a save.
        /// </summary>
        public long RestsUntil { get; set; }

        public Look Look { get; } = new Look();

        /// <summary>
        /// What it plays and what waits to be played. The word "default_anim" names what it is to loop, if it has one.
        /// </summary>
        public Animation Animation { get; } = new Animation();

        /// <summary>
        /// For what the part Movers moves or sets off: what it is doing and what comes next. Null for anything else.
        /// </summary>
        public Motion Mover { get; set; }

        /// <summary>For who walks by ticks: his way, and how far he has come. Null for anything else.</summary>
        public WalkState Walk { get; set; }

        /// <summary>For who talks, or has just talked: with whom, and what he does. Null for anybody else.</summary>
        public TalkState Talk { get; set; }

        /// <summary>The sound it makes all the time; null for none.</summary>
        public string Hum { get; set; }

        /// <summary>
        /// What streams out of it, such as smoke. Null until the part Particles has read what the map writes about it,
        /// which one from a save goes without. Written by Particles, and by Saves for one of a save.
        /// </summary>
        public IList<Plume> Plumes { get; set; }

        /// <summary>
        /// Whether a script made it, such as a car that flies past. A save leaves it out, as the game's do: the script
        /// makes another one when it begins again. That goes for one that stays when its script is over, too. Written
        /// by the part Scenes.
        /// </summary>
        public bool IsOfScript { get; set; }

        /// <summary>
        /// The blocks that a save had about it, as they were: what no part understands of them is written back from
        /// here. Null for what was made since. Only the part Saves looks into it.
        /// </summary>
        public byte[] Unread { get; set; }

        /// <summary>
        /// Writes a word anew, or one that was not there. That alone changes nothing of what was made of the words
        /// before, such as its look: who asks for it does that.
        /// </summary>
        /// <param name="key">In any case.</param>
        public void SetWord(string key, string value)
        {
            if (ownWords == null)
            {
                ownWords = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                if (Words != null)
                {
                    foreach (KeyValuePair<string, string> word in Words)
                    {
                        ownWords[word.Key] = word.Value;
                    }
                }

                Words = ownWords;
            }

            ownWords[key] = value;
        }

        /// <summary>Moves it. It is drawn going there until the next tick.</summary>
        public void MoveTo(Vector3 place, Vector3 angles)
        {
            BeginMove();
            Place = placeNext = place;
            Angles = anglesNext = angles;
        }

        /// <summary>
        /// Moves it in a frame, for who may do so again in every frame, as dialogs do. It stands there at once, but is
        /// drawn going there only from the next tick to the one after, evenly: where it is drawn going now does not
        /// change between two ticks. Of several places in a tick only the last one counts for that.
        /// </summary>
        public void GlideTo(Vector3 place, Vector3 angles)
        {
            BeginMove();
            Place = place;
            Angles = angles;
        }

        /// <summary>Puts it somewhere at once.</summary>
        public void PutAt(Vector3 place, Vector3 angles)
        {
            Place = placeBefore = placeNext = place;
            Angles = anglesBefore = anglesNext = angles;
            movedAt = level.Ticks;
            if (!isPlaced)
            {
                isPlaced = true;
                HomeYaw = MathF.Truncate(angles.Y);
            }
        }

        /// <summary>
        /// Moves it on by itself, for who walks by frames and not by ticks. Its step is drawn at once. If something has
        /// carried it in this tick, it is still drawn on the way that it was carried, as what carries it is.
        /// </summary>
        public void StepTo(Vector3 place, Vector3 angles)
        {
            BeginMove();
            placeBefore = Along(placeBefore, Place, place);
            anglesBefore = Along(anglesBefore, Angles, angles);
            placeNext = Along(placeNext, Place, place);
            anglesNext = Along(anglesNext, Angles, angles);
            Place = place;
            Angles = angles;
        }

        /// <summary>
        /// Gives its look another scale. It is drawn growing or shrinking to that until the next tick.
        /// </summary>
        public void ScaleTo(Vector3 scale)
        {
            if (scaledAt != level.Ticks)
            {
                scaleBefore = Look.Scale;
                scaledAt = level.Ticks;
            }

            Look.Scale = scaledTo = scale;
        }

        /// <summary>Takes hold of it; who drove it before waits.</summary>
        public void Take(Driver driver) => takenBy |= Bit(driver);

        /// <summary>Lets go of it; who drove it before goes on.</summary>
        public void LetGo(Driver driver) => takenBy &= ~Bit(driver);

        // Notes how it is drawn in this tick as long as nobody moves it, before somebody does.
        private void BeginMove()
        {
            if (movedAt != level.Ticks)
            {
                placeBefore = PlaceBefore;
                anglesBefore = AnglesBefore;
                placeNext = Place;
                anglesNext = Angles;
                movedAt = level.Ticks;
            }
        }

        // Takes something along on a step. What is where the step begins is then just where it ends.
        private static Vector3 Along(Vector3 what, Vector3 from, Vector3 to) => what == from ? to : what + (to - from);

        // Nobody has the lowest bit, which says nothing.
        private static int Bit(Driver driver) => 1 << (int)driver;
    }
}
