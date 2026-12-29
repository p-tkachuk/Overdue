using System;
using Overdue.Animations;
using Overdue.Asking;
using Overdue.Cutscenes;
using Overdue.Holding;
using Overdue.Leading;
using Overdue.Levels;
using Overdue.Settings;
using Overdue.Showing;
using Overdue.Timing;

namespace Overdue.Scenes
{
    /// <summary>What scenes need of other parts, whichever level is played.</summary>
    internal sealed class Surroundings
    {
        public ICutscenes Cutscenes { get; set; }

        public ScriptFiles Files { get; set; }

        public ILevels Levels { get; set; }

        public IAnimations Animations { get; set; }

        public Clock Clock { get; set; }

        public Holds Holds { get; set; }

        public Views Views { get; set; }

        public ILens Lens { get; set; }

        public IRequests Requests { get; set; }

        /// <summary>The parts that are asked for what one hears and sees for a moment.</summary>
        public EffectParts Effects { get; set; }

        /// <summary>The commands of the console.</summary>
        public ICommands Console { get; set; }

        public LogOnce Log { get; set; }

        /// <summary>What the player has chosen.</summary>
        public Choices Choices { get; set; }

        /// <summary>The battle that goes on now, which can change in the middle of a script; null for none.</summary>
        public ISceneFight Fight { get; set; }

        /// <summary>Told before the place is read to which the view glides from a scene; null for nobody.</summary>
        public Action GlidingBack { get; set; }
    }
}
