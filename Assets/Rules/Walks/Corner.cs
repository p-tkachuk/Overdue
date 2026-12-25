using System.Collections.Generic;
using Overdue.Levels;

namespace Overdue.Walks
{
    /// <summary>
    /// A corner of the map's paths: what it asks of who comes to it, and where the way goes on from there.
    /// </summary>
    internal sealed class Corner
    {
        public const string CLASS = "path_corner";

        /// <summary>What stands between the names of a target, and between animations.</summary>
        public const char BETWEEN = ';';

        private const char RUN = '*';
        private const double WAIT_OF_END = -1;

        private const float NEAR = 33f;
        private const float NEAR_TO_STAND = 25f;

        private readonly List<Corner> next = new List<Corner>();
        private int turn;

        public Corner(Entity entity)
        {
            Entity = entity;
            Target = WalkWords.Text(entity, WalkWords.TARGET);
            double wait = WalkWords.Number(entity, "wait");
            IsEnd = Target.Length == 0 || wait == WAIT_OF_END;
            Seconds = IsEnd ? Waits.AT_END : wait;
            Reach = IsEnd || wait != 0 ? NEAR_TO_STAND : NEAR;
            Yaw = Yaws.Within((float)WalkWords.Number(entity, "angle"));
            Animation = WalkWords.Text(entity, "pathanim").Split(BETWEEN)[0];
            Line = WalkWords.Text(entity, "touchconsole");
            Entry = WalkWords.Text(entity, WalkWords.SEQUENCE);
        }

        public Entity Entity { get; }

        /// <summary>The names of the next ones as the map writes them; empty for none.</summary>
        public string Target { get; }

        /// <summary>Whether whoever comes here stays for good.</summary>
        public bool IsEnd { get; }

        /// <summary>Whether whoever leaves runs until he comes to the next one.</summary>
        public bool MakesRun => Target.Length > 0 && Target[0] == RUN;

        /// <summary>Whether one can go on from here.</summary>
        public bool LeadsOn => !IsEnd && next.Count > 0;

        /// <summary>How long one stands here; 0 and less for not at all.</summary>
        public double Seconds { get; }

        /// <summary>One who is nearer than this over the ground has come here.</summary>
        public float Reach { get; }

        /// <summary>The way one turns who stands here.</summary>
        public float Yaw { get; }

        /// <summary>What one plays who stands here; empty for nothing.</summary>
        public string Animation { get; }

        /// <summary>For the console; empty for none, as is the next.</summary>
        public string Line { get; }

        public string Entry { get; }

        public void Add(Corner other) => next.Add(other);

        /// <summary>Forgets where the way goes on, but not whose turn it is.</summary>
        public void ForgetNext() => next.Clear();

        /// <summary>
        /// Whose turn it is to leave goes there. The first gets the second of the next ones, and so on in a round.
        /// </summary>
        /// <returns>This one when nothing leads on from the one whose turn it is, or from here.</returns>
        public Corner Leave()
        {
            if (!LeadsOn)
            {
                return this;
            }

            turn = (turn + 1) % next.Count;
            return next[turn].LeadsOn || next[turn].IsEnd ? next[turn] : this;
        }
    }
}
