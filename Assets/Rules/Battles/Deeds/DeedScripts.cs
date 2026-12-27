using System;
using Overdue.Levels;
using Overdue.Scenes;

namespace Overdue.Battles
{
    /// <summary>Plays the scripts by which deeds are shown.</summary>
    internal sealed class DeedScripts
    {
        private readonly IScenes scenes;
        private readonly RunningDeeds deeds;

        public DeedScripts(IScenes scenes, RunningDeeds deeds)
        {
            this.scenes = scenes;
            this.deeds = deeds;
        }

        /// <summary>
        /// Plays the script of a deed. All that its end needs has to be there before, as the script can end, and the
        /// next deed begin, before this returns.
        /// </summary>
        /// <param name="hasView">Whether it has the view; else it plays beside the game.</param>
        /// <param name="between">The two between whom it is played; null for nobody.</param>
        /// <param name="ended">Is run when the script has ended, unless the deed was called off before.</param>
        public void Play(RunningDeed deed, string name, bool hasView, (Entity Source, Entity Target) between,
            Action ended)
        {
            deed.HasScene = hasView;
            scenes.Play(new SceneOrder(name)
            {
                IsAmbient = !hasView,
                GlidesBack = hasView,
                Source = between.Source,
                Target = between.Target,
                Then = () =>
                {
                    if (deeds.GoesOn(deed))
                    {
                        deed.HasScene = false;
                        ended();
                    }
                },
            });
        }
    }
}
