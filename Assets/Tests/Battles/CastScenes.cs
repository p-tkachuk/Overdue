using System;
using System.Collections.Generic;
using System.Linq;
using Overdue.Cutscenes;
using Overdue.Leading;
using Overdue.Levels;
using Overdue.Movers;
using Overdue.Scenes;
using Overdue.Showing;

namespace Overdue.Tests
{
    /// <summary>Stands in for the scenes: it plays nothing, and each script ends when a test says so.</summary>
    internal sealed class CastScenes : IScenes
    {
        private readonly List<string> diary;
        private readonly ISet<string> there;

        /// <param name="there">The names of the scripts that can be played.</param>
        public CastScenes(List<string> diary, ISet<string> there)
        {
            this.diary = diary;
            this.there = there;
        }

        /// <summary>All that was asked for, the oldest first.</summary>
        public List<CastScript> Played { get; } = new List<CastScript>();

        public ISceneFight Fight { get; set; }

        public Action<ICutscene, string> Beginning { get; set; }

        public Action GlidingBack { get; set; }

        public bool CanSkip => throw new NotSupportedException();

        public IScene Play(SceneOrder order)
        {
            var script = new CastScript(order);
            Played.Add(script);
            diary.Add($"play {order.Script}");
            if (!there.Contains(order.Script))
            {
                script.End();
                return null;
            }

            return script;
        }

        public void StopAll()
        {
            diary.Add("stop all");
            foreach (CastScript script in Played.Where(one => !one.Order.IsAmbient))
            {
                script.Stop();
            }
        }

        public void BeginStory() => throw new NotSupportedException();

        public void Enter(Level level, IMoversRun movers, ILeaderViewRun view) => throw new NotSupportedException();

        public void Leave() => throw new NotSupportedException();

        public void Tick() => throw new NotSupportedException();

        public void Frame() => throw new NotSupportedException();

        public void Show(Shown shown) => throw new NotSupportedException();

        public void Skip() => throw new NotSupportedException();
    }

    /// <summary>A script that is said to play.</summary>
    internal sealed class CastScript : IScene
    {
        public CastScript(SceneOrder order) => Order = order;

        public SceneOrder Order { get; }

        public string Name => Order.Script;

        public bool IsPlaying { get; private set; } = true;

        /// <summary>It has come to its end.</summary>
        public void End()
        {
            if (!IsPlaying)
            {
                throw new InvalidOperationException($"{Name} does not play any more.");
            }

            IsPlaying = false;
            Order.Then?.Invoke();
        }

        public void Stop() => IsPlaying = false;
    }
}
