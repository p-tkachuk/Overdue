using System.Linq;

namespace Overdue.Cutscenes
{
    /// <summary>The paths of one actor.</summary>
    internal sealed class ActorPaths
    {
        public Timeline<CurveNode> Place { get; set; } = Timeline<CurveNode>.NONE;

        public Timeline<CurveNode> Roll { get; set; } = Timeline<CurveNode>.NONE;

        /// <summary>The number of the actor looked at.</summary>
        public Timeline<int> Look { get; set; } = Timeline<int>.NONE;

        /// <summary>The texts with its commands.</summary>
        public Timeline<string> Orders { get; set; } = Timeline<string>.NONE;

        public Timeline<CurveNode> Size { get; set; } = Timeline<CurveNode>.NONE;

        public bool HasNodes => Place.Count + Roll.Count + Look.Count + Orders.Count + Size.Count > 0;

        public int LastTick =>
            new[] { Place.LastTick, Roll.LastTick, Look.LastTick, Orders.LastTick, Size.LastTick }.Max();

        public ActorPaths WorkedOut(BattleSides sides) => new ActorPaths
        {
            Place = Place.With(node => node.WorkedOut(sides)),
            Roll = Roll,
            Look = Look,
            Orders = Orders,
            Size = Size,
        };
    }

    /// <summary>All paths of a script: those of every actor, and the scene's three.</summary>
    internal sealed class ScriptPaths
    {
        public ScriptPaths()
            : this(Enumerable.Range(0, CutsceneLimits.ACTORS).Select(actor => new ActorPaths()).ToArray())
        {
        }

        private ScriptPaths(ActorPaths[] actors)
        {
            Actors = actors;
        }

        public ActorPaths[] Actors { get; }

        /// <summary>The texts with the scene's commands.</summary>
        public Timeline<string> Orders { get; set; } = Timeline<string>.NONE;

        public Timeline<CurveNode> AngleOfView { get; set; } = Timeline<CurveNode>.NONE;

        /// <summary>The number of the actor that is the camera.</summary>
        public Timeline<int> Camera { get; set; } = Timeline<int>.NONE;

        /// <summary>The tick at which the last node of all paths is reached.</summary>
        public int LastTick() =>
            Actors.Select(actor => actor.LastTick)
                .Concat(new[] { Orders.LastTick, AngleOfView.LastTick, Camera.LastTick })
                .Max();

        public ScriptPaths WorkedOut(BattleSides sides) =>
            new ScriptPaths(Actors.Select(actor => actor.WorkedOut(sides)).ToArray())
            {
                Orders = Orders,
                AngleOfView = AngleOfView,
                Camera = Camera,
            };
    }
}
