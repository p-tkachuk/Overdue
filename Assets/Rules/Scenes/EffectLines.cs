using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Overdue.Asking;
using Overdue.Cutscenes;
using Overdue.Levels;

namespace Overdue.Scenes
{
    /// <summary>The commands of dialogs for what one sees for a moment: flashes, black bars and beams.</summary>
    internal sealed class EffectLines
    {
        // Where the words stand. Those of a beam begin with its two ends, each with a spot.
        private const int GREEN = 1;
        private const int BLUE = 2;
        private const int ALPHA = 3;
        private const int TIME = 4;
        private const int TARGET = 2;

        // Those of the bars: from which height to which, and in how many thousandths of a second.
        private const int TO = 1;
        private const int THOUSANDTHS = 2;
        private const double IN_A_SECOND = 1000;

        private readonly ICutscenes cutscenes;

        public EffectLines(ICutscenes cutscenes)
        {
            this.cutscenes = cutscenes;
        }

        public void AddTo(LevelTable dialogs)
        {
            dialogs.Add("flashscreenf", (scenes, call) => scenes.Effects.Veil.GoTo(
                new Vector4(Real(call, 0), Real(call, GREEN), Real(call, BLUE), Real(call, ALPHA)), Real(call, TIME)));
            dialogs.Add("letterbox", MoveBars);
            dialogs.Add("BEAM_CreateBeamEx", MakeBeam);
            dialogs.Add("BEAM_KillBeam", (scenes, call) =>
            {
                if (scenes.Finder.ByNumber((int)call.Number(0)) is Entity source)
                {
                    scenes.Effects.Beams.End(source);
                }
            });
        }

        // One number is a height that is there at once. Two say nothing.
        private static void MoveBars(LevelScenes scenes, ICall call)
        {
            if (call.Count == 1)
            {
                scenes.Effects.Letterbox.Go(Real(call, 0), Real(call, 0), 0);
            }
            else if (call.Count > THOUSANDTHS)
            {
                scenes.Effects.Letterbox.Go(
                    Real(call, 0), Real(call, TO), call.Number(THOUSANDTHS) / IN_A_SECOND);
            }
        }

        private void MakeBeam(LevelScenes scenes, ICall call)
        {
            List<string> words = Enumerable.Range(0, call.Count).Select(call.Text).ToList();
            scenes.Effects.Beams.Add(
                cutscenes.DialogBeam(words), scenes.Finder.ByNumber((int)call.Number(0)),
                scenes.Finder.ByNumber((int)call.Number(TARGET)));
        }

        private static float Real(ICall call, int index) => (float)call.Number(index);
    }
}
