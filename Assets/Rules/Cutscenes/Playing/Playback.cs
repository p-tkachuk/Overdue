using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;

namespace Overdue.Cutscenes
{
    internal sealed class Playback : IPlayback
    {
        private const float USUAL_FIELD_OF_VIEW = 90f;

        /// <summary>How far ahead of the view the actor starts that the camera looks at.</summary>
        private const float START_AHEAD = 100f;

        private readonly int lastTick;
        private readonly ActorRun[] actors;
        private readonly OrderRun sceneOrders;
        private readonly CurveRun angleOfView;
        private readonly ChoiceRun camera;
        private readonly CommandText commandText;

        /// <summary>The commands that came up and have not been taken.</summary>
        private readonly List<Order> orders = new List<Order>();

        private int tick;

        public Playback(ScriptPaths paths, CommandText commandText)
        {
            this.commandText = commandText;
            lastTick = paths.LastTick();
            actors = paths.Actors.Select((actor, number) => new ActorRun(number, actor)).ToArray();
            sceneOrders = new OrderRun(paths.Orders, CutsceneLimits.SCENE);
            angleOfView = new CurveRun(paths.AngleOfView, new Vector3(USUAL_FIELD_OF_VIEW, 0f, 0f));
            camera = new ChoiceRun(paths.Camera);
        }

        public float Time => tick * CutsceneLimits.TICK;

        public int Camera => camera.Actor ?? 0;

        public float FieldOfView => angleOfView.Value.X;

        public Vector3 CameraRate => actors[Camera].Place.Rate;

        public Vector3 LookRate { get; private set; }

        public void Start(Vector3 viewPlace, Vector3 viewAngles, float fieldOfView)
        {
            float usedFieldOfView = fieldOfView == 0f ? USUAL_FIELD_OF_VIEW : fieldOfView;
            BeginAtRest(viewPlace, usedFieldOfView);

            // Who is the camera and whom it looks at is known once the nodes at the start have been taken.
            MovePaths();
            LookedAtBy(actors[Camera])?.Place.BeginCurveAt(
                viewPlace + Directions.DirectionOf(viewAngles) * START_AHEAD);
            TakeNodes();
        }

        public void StartBesideTheGame()
        {
            BeginAtRest(Vector3.Zero, FieldOfView);
            TakeNodes();
        }

        public void StartAgain() => BeginFrom(this);

        public void StartAfter(IPlayback previous)
        {
            if (!(previous is Playback before))
            {
                throw new ArgumentException("The script before has to be a playback of this system.", nameof(previous));
            }

            LookRate = before.LookRate;
            BeginFrom(before);
        }

        public bool Step(float seconds)
        {
            tick += Math.Max(0, Ticks.Of(seconds));
            TakeNodes();
            return tick < lastTick;
        }

        public IReadOnlyList<ICutsceneCommand> TakeCommands(ICollection<string> warnings)
        {
            var commands = new List<ICutsceneCommand>();
            foreach (Order order in orders)
            {
                commandText.Split(order.Actor, order.Text, commands, warnings);
            }

            orders.Clear();
            return commands;
        }

        public Vector3 PlaceOf(int actor) => actors[actor].Place.Value;

        public Vector3 AnglesOf(int actor) => actors[actor].Angles;

        public Vector3 ScaleOf(int actor) => actors[actor].Scale;

        public bool IsUsed(int actor) => actors[actor].IsUsed;

        public bool IsScaled(int actor) => actors[actor].IsScaled;

        public void Anchor(int actor, Vector3 place, bool always)
        {
            if (actor >= 0 && actor < actors.Length)
            {
                actors[actor].Place.Anchor(place, always);
            }
        }

        public void Put(int actor, Vector3 place) => Anchor(actor, place, true);

        private void BeginAtRest(Vector3 place, float fieldOfView)
        {
            foreach (ActorRun actor in actors)
            {
                actor.Begin(place);
            }

            angleOfView.Begin(new Vector3(fieldOfView, 0f, 0f), Vector3.Zero);
            LookRate = Vector3.Zero;
            BeginScene();
        }

        /// <summary>Starts with every path where that of a playback is now, which can be this one.</summary>
        private void BeginFrom(Playback before)
        {
            for (int number = 0; number < actors.Length; number++)
            {
                actors[number].BeginFrom(before.actors[number]);
            }

            angleOfView.Begin(before.angleOfView.Value, before.angleOfView.Rate);
            BeginScene();
            TakeNodes();
        }

        private void BeginScene()
        {
            tick = 0;
            sceneOrders.Begin();
            camera.Begin();
        }

        /// <summary>Brings everything to the tick.</summary>
        private void TakeNodes()
        {
            MovePaths();
            foreach (ActorRun actor in actors)
            {
                actor.Face(LookedAtBy(actor));
            }

            ActorRun cameraActor = actors[Camera];
            if (cameraActor.Place.HasNodes)
            {
                LookRate = (LookedAtBy(cameraActor) ?? cameraActor).Place.Rate;
            }

            GiveOrders();
        }

        private void MovePaths()
        {
            foreach (ActorRun actor in actors)
            {
                actor.MoveTo(tick);
            }

            angleOfView.MoveTo(tick);
            camera.MoveTo(tick);
        }

        /// <summary>Gives the commands up to the tick, actor by actor and the scene's last.</summary>
        private void GiveOrders()
        {
            foreach (ActorRun actor in actors)
            {
                actor.GiveOrders(tick, orders);
            }

            sceneOrders.MoveTo(tick, orders);
        }

        private ActorRun LookedAtBy(ActorRun actor) => actor.LooksAt is int number ? actors[number] : null;
    }
}
