using System;
using System.Collections.Generic;
using System.Numerics;
using Overdue.Asking;
using Overdue.Levels;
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
    }

    /// <summary>Notes what was asked of other parts, in one list: "entry 5:10", "line fog 1".</summary>
    internal sealed class HeardRequests : IRequests
    {
        public List<string> Asked { get; } = new List<string>();

        public void RunLine(string line) => Asked.Add("line " + line);

        public void RunEntry(string entry) => Asked.Add("entry " + entry);

        public void Go(string mapName, string start) => Asked.Add($"go {mapName} {start}");

        public void Fight(string battle) => Asked.Add("fight " + battle);

        public void Talk(Entity with, string entry) => Asked.Add($"talk {with.Number} {entry}");

        public void PickUp(Entity thing) => Asked.Add($"pick up {thing.Number}");
    }
}
