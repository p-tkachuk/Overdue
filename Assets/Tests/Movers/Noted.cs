using System.Collections.Generic;
using System.Numerics;
using System;
using Overdue.Asking;
using Overdue.Levels;
using Overdue.Pictures;
using Overdue.Showing;

namespace Overdue.Tests
{
    /// <summary>Notes the sounds that were asked for: whose, and which.</summary>
    internal sealed class NotedMachine : IMachine
    {
        public List<(Entity Source, string Name)> Heard { get; } = new List<(Entity, string)>();

        public void Play(SoundCue cue) => Heard.Add((cue.Source, cue.Name));

        public void Hush(Entity source)
        {
        }

        public void MovePointer(Vector2 place) => throw new NotSupportedException("Nobody moves the pointer here.");

        public void Quit() => throw new NotSupportedException("Nobody ends the program here.");

        public void Photograph(int width, int height, Action<Picture> taken) => throw new NotSupportedException();
    }

    /// <summary>Notes what was asked of other parts, in one list: "entry 5:10", "line fog 1", "say Hello".</summary>
    internal sealed class HeardRequests : IRequests
    {
        public List<string> Asked { get; } = new List<string>();

        public void RunLine(string line) => Asked.Add("line " + line);

        public void RunEntry(string entry) => Asked.Add("entry " + entry);

        public void Go(string mapName, string start) => Asked.Add($"go {mapName} {start}");

        public void Fight(string battle) => Asked.Add("fight " + battle);

        public void Say(string message) => Asked.Add("say " + message);

        public void Talk(Entity with, string entry) => throw new NotSupportedException("Nobody talks here.");

        public void PickUp(Entity thing) => throw new NotSupportedException("Nobody picks anything up here.");

        /// <summary>Whole numbers are enough here: "throw 0 0 210".</summary>
        public void Throw(Vector3 speed) => Asked.Add(FormattableString.Invariant(
            $"throw {Whole(speed.X)} {Whole(speed.Y)} {Whole(speed.Z)}"));

        // Without the sign of a zero.
        private static int Whole(float number) => (int)MathF.Round(number);
    }
}
