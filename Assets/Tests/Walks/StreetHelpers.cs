using System;
using System.Collections.Generic;
using System.Numerics;
using Overdue.Asking;
using Overdue.Collision;
using Overdue.Levels;
using Overdue.Maps;
using Overdue.Movers;

namespace Overdue.Tests
{
    /// <summary>Notes what walkers use and touch, and does nothing else unless a test says so.</summary>
    internal sealed class StreetMovers : IMoversRun
    {
        public List<(Entity What, Entity Who)> Used { get; } = new List<(Entity, Entity)>();

        public List<(Entity What, Entity Who)> Touched { get; } = new List<(Entity, Entity)>();

        /// <summary>What a use does; null for nothing.</summary>
        public Action<Entity> WhenUsed { get; set; }

        public void Use(Entity used, Entity user)
        {
            Used.Add((used, user));
            WhenUsed?.Invoke(used);
        }

        public void Touch(Entity met, Entity mover) => Touched.Add((met, mover));

        public void Tick(Entity entity) => throw new NotSupportedException("Play asks for this.");

        public void UseNamed(string name) => throw new NotSupportedException("Nobody uses anything by name here.");
    }

    /// <summary>Notes the lines and entries that were asked for: "line fog 1", "entry 5:10".</summary>
    internal sealed class StreetRequests : IRequests
    {
        public List<string> Asked { get; } = new List<string>();

        /// <summary>What is done with a request before it returns; null for nothing.</summary>
        public Action<string> WhenAsked { get; set; }

        public void RunLine(string line) => Note("line " + line);

        public void RunEntry(string entry) => Note("entry " + entry);

        public void Go(string mapName, string start) => throw new NotSupportedException();

        public void Fight(string battle) => throw new NotSupportedException();

        public void Talk(Entity with, string entry) => throw new NotSupportedException();

        public void PickUp(Entity thing) => throw new NotSupportedException();

        public void Say(string message) => throw new NotSupportedException();

        public void Throw(Vector3 speed) => throw new NotSupportedException();

        private void Note(string request)
        {
            Asked.Add(request);
            WhenAsked?.Invoke(request);
        }
    }

    /// <summary>A space that counts what it is asked, as that is what a walk costs.</summary>
    internal sealed class CountedSpace : ISpace
    {
        private readonly ISpace space;

        public CountedSpace(ISpace space)
        {
            this.space = space;
        }

        public int Moves { get; set; }

        public Meeting Move(Vector3 from, Vector3 to, Vector3 lowest, Vector3 highest, in Obstacles obstacles)
        {
            Moves++;
            return space.Move(from, to, lowest, highest, obstacles);
        }

        public Matter At(Vector3 point) => space.At(point);

        public void FindTouched(Vector3 lowest, Vector3 highest, Stops kind, List<Entity> found) =>
            space.FindTouched(lowest, highest, kind, found);
    }
}
