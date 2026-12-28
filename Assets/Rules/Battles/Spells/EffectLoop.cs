using System.Collections.Generic;
using System.Linq;
using Overdue.Scenes;

namespace Overdue.Battles
{
    /// <summary>The script that goes round on somebody and lets one see an effect of his.</summary>
    internal sealed class EffectLoop
    {
        // One that has less left has run out when it is gone, and was not taken from him.
        private const float NOTHING_LEFT = 0.01f;

        private readonly IScene scene;
        private readonly LoopedEffects kinds;

        // Those on him that pass, as they were when it was looked last.
        private readonly List<EffectOn> passing = new List<EffectOn>();

        public EffectLoop(Fighter on, string effect, IScene scene, LoopedEffects kinds)
        {
            On = on;
            Effect = effect;
            this.scene = scene;
            this.kinds = kinds;
            Note();
        }

        public Fighter On { get; }

        /// <summary>The one that is seen.</summary>
        public string Effect { get; }

        public bool IsPlaying => scene.IsPlaying;

        public void Stop() => scene.Stop();

        /// <summary>
        /// Whether any effect that passes, also another one than that which is seen, has run out since the last
        /// <see cref="Note"/>. The dead lose theirs however much was left.
        /// </summary>
        public bool HasOneRunOut() =>
            passing.Any(one => (On.IsDead || one.Left < NOTHING_LEFT) && !On.Effects.Contains(one));

        /// <summary>Looks at what is on him now.</summary>
        public void Note()
        {
            passing.Clear();
            passing.AddRange(On.Effects.Where(kinds.Passes));
        }
    }
}
