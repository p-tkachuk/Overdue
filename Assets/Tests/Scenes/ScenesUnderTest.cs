using System;
using Overdue.Animations;
using Overdue.Asking;
using Overdue.Collision;
using Overdue.Cutscenes;
using Overdue.Files;
using Overdue.Holding;
using Overdue.Leading;
using Overdue.Levels;
using Overdue.Scenes;
using Overdue.Settings;
using Overdue.Showing;
using Overdue.Timing;

namespace Overdue.Tests
{
    /// <summary>Makes what the tests are about, and the finished parts that it stands on.</summary>
    internal static class ScenesUnderTest
    {
        public static IScenes Create(
            IGameFiles files, ILevels levels, IAnimations animations, Clock clock, Holds holds, Views views,
            ILens lens, IRequests requests, ICommands console, ICommands dialogs, EffectParts effects,
            Action<string> log, Choices choices = null) =>
            new ScenePlayer(
                Cutscenes(), files, levels, animations, clock, holds, views, lens, requests, console, dialogs,
                effects, log, choices);

        public static ICutscenes Cutscenes() => new CutsceneSystem();

        public static ICollision Space() => new Spaces();
    }
}
