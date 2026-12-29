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
    internal sealed class ScenesOnCall : IScenes
    {
        private readonly List<string> diary;

        public ScenesOnCall(List<string> diary) => this.diary = diary;

        /// <summary>All that was asked for, the oldest first.</summary>
        public List<PlayedScript> Played { get; } = new List<PlayedScript>();

        /// <summary>The names of scripts that cannot be played.</summary>
        public HashSet<string> Missing { get; } = new HashSet<string>();

        public PlayedScript Last => Played[Played.Count - 1];

        public ISceneFight Fight { get; set; }

        public Action<ICutscene, string> Beginning { get; set; }

        public Action GlidingBack { get; set; }

        public bool CanSkip => throw new NotSupportedException();

        public IScene Play(SceneOrder order)
        {
            var script = new PlayedScript(order);
            Played.Add(script);
            diary.Add($"play {order.Script}");
            if (Missing.Contains(order.Script))
            {
                script.End();
                return null;
            }

            return script;
        }

        public void StopAll()
        {
            diary.Add("stop all");
            foreach (PlayedScript script in Played.Where(one => !one.Order.IsAmbient))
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
    internal sealed class PlayedScript : IScene
    {
        public PlayedScript(SceneOrder order) => Order = order;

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
