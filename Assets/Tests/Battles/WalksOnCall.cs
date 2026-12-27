using System;
using System.Collections.Generic;
using System.Numerics;
using Overdue.Levels;
using Overdue.Walks;

namespace Overdue.Tests
{
    /// <summary>
    /// Stands in for the walkers: nobody gets anywhere before the test says so with <see cref="LetArrive"/>.
    /// </summary>
    internal sealed class WalksOnCall : IWalksRun
    {
        private readonly Level level;
        private readonly HashSet<Entity> arriving = new HashSet<Entity>();

        public WalksOnCall(Level level) => this.level = level;

        /// <summary>What was asked, such as "send 3", "tick 3" or "stop 3", with the numbers of the entities.</summary>
        public List<string> Asked { get; } = new List<string>();

        /// <summary>Whether an errand was sent that was not to begin at once.</summary>
        public bool WasSentForLater { get; private set; }

        /// <summary>His next tick is the one in which he is there.</summary>
        public void LetArrive(Entity who) => arriving.Add(who);

        public void Tick(Entity who)
        {
            Asked.Add($"tick {who.Number}");
            if (arriving.Remove(who))
            {
                who.Walk.Errand = null;
                who.Walk.Finished++;
            }
        }

        public void Send(Entity who, Errand errand, bool isAtOnce = true)
        {
            Asked.Add($"send {who.Number}");
            WasSentForLater |= !isAtOnce;
            who.Walk ??= new WalkState { Finished = 7 };
            who.Walk.Errand = errand;
            who.Take(Driver.Walk);
        }

        public void Stop(Entity who)
        {
            Asked.Add($"stop {who.Number}");
            arriving.Remove(who);
            if (who.Walk != null)
            {
                who.Walk.Errand = null;
                who.Walk.Follows = null;
            }

            who.LetGo(Driver.Walk);
        }

        /// <summary>A tick of the level, and what was asked of the walkers in it.</summary>
        public string TickOf(Action stage)
        {
            level.Ticks++;
            int before = Asked.Count;
            stage();
            return string.Join(", ", Asked.GetRange(before, Asked.Count - before));
        }

        public void Push(Entity met, Entity by) => throw new NotSupportedException();

        public bool SendAlong(Entity who, string corner) => throw new NotSupportedException();

        public void Stand(Entity who, float seconds, float? yaw = null) => throw new NotSupportedException();

        public void Follow(Entity who, Entity whom, float distance) => throw new NotSupportedException();

        public bool Turn(Entity who, float yaw) => throw new NotSupportedException();
    }
}
