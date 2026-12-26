using System;
using System.Collections.Generic;
using Overdue.Asking;
using Overdue.Leading;
using Overdue.Levels;
using Overdue.Walks;

namespace Overdue.Tests
{
    /// <summary>The table of the dialogs' commands.</summary>
    internal sealed class TalkTable : ICommands
    {
        private readonly Dictionary<string, Action<ICall>> all =
            new Dictionary<string, Action<ICall>>(StringComparer.OrdinalIgnoreCase);

        public IReadOnlyCollection<string> Names => all.Keys;

        public void Add(string name, Action<ICall> command) => all.Add(name, command);

        public bool Has(string name) => all.ContainsKey(name);

        public bool Run(ICall call)
        {
            bool isThere = all.TryGetValue(call.Name, out Action<ICall> command);
            command?.Invoke(call);
            return isThere;
        }
    }

    /// <summary>A line of a dialog whose words are parted by blanks.</summary>
    internal sealed class TalkCall : ICall
    {
        private readonly string[] words;

        public TalkCall(string line)
        {
            words = line.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            Rest = line.Substring(Name.Length).Trim();
        }

        public string Name => words[0];

        public int Count => words.Length - 1;

        public string Rest { get; }

        public string Text(int index) => Word(index);

        public double Number(int index) => double.TryParse(Word(index), out double number) ? number : 0;

        public string Word(int index) => index < Count ? words[index + 1] : string.Empty;

        public void Answer(int index, double value) => throw new NotSupportedException("Nothing is to be answered.");

        public void Answer(int index, string text) => throw new NotSupportedException("Nothing is to be answered.");
    }

    /// <summary>Whom the player has chosen.</summary>
    internal sealed class TalkChoice : ILeaderAheadRun
    {
        public bool IsForSkill { get; set; }

        public Entity PointedAt { get; set; }

        public void Frame(bool isTurning) => throw new NotSupportedException("That is for Play.");
    }

    /// <summary>The walks, of whom only turns are asked: 25 degrees at a time, the shorter way round.</summary>
    internal sealed class TalkWalks : IWalksRun
    {
        private const float MOST = 25f;
        private const float FULL_TURN = 360f;

        // A yaw that is worked out in another way differs by as much.
        private const float NEARLY = 0.01f;

        public bool Turn(Entity who, float yaw)
        {
            float way = MathF.IEEERemainder(yaw - who.Angles.Y, FULL_TURN);
            float to = MathF.Abs(way) <= MOST ? yaw : who.Angles.Y + (way < 0f ? -MOST : MOST);
            float within = (to % FULL_TURN + FULL_TURN) % FULL_TURN;
            if (MathF.Abs(MathF.IEEERemainder(within - who.Angles.Y, FULL_TURN)) > NEARLY)
            {
                who.MoveTo(who.Place, new System.Numerics.Vector3(who.Angles.X, within, who.Angles.Z));
            }

            return MathF.Abs(way) <= MOST;
        }

        public void Tick(Entity who) => throw NotAsked();

        public void Push(Entity met, Entity by) => throw NotAsked();

        public void Send(Entity who, Errand errand, bool isAtOnce = true) => throw NotAsked();

        public bool SendAlong(Entity who, string corner) => throw NotAsked();

        public void Stand(Entity who, float seconds, float? yaw = null) => throw NotAsked();

        public void Follow(Entity who, Entity whom, float distance) => throw NotAsked();

        public void Stop(Entity who) => throw NotAsked();

        private static Exception NotAsked() => new NotSupportedException("Of the walks only turns are to be asked.");
    }
}
