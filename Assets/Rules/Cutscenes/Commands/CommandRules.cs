using System.Collections.Generic;

namespace Overdue.Cutscenes
{
    /// <summary>The commands there are, by their names in lower case.</summary>
    internal static class CommandRules
    {
        private static readonly Dictionary<string, CommandRule> RULES = new Dictionary<string, CommandRule>();

        static CommandRules()
        {
            ForActors(
                fewest: 0, "animclear", "markmonster", "npkill", "rotclear", "soundclear", "sounddeath", "soundpain",
                "unlink");
            ForActors(
                fewest: 1, "alpha", "antiroll", "diffuse", "dupent", "envmap", "floor", "hidden", "lightsrc",
                "linkclass", "linkent", "newent", "npsimple", "playdialogue", "procval", "relent", "soundonce",
                "swapmdl", "unstick");
            ForActors(fewest: 2, "linkbattle", "npff", "particles", "radius_attack", "scrolltex", "setglow");
            ForActors(
                fewest: 3, "animframe", "animhold", "animloop", "animonce", "entquake", "lighting", "morphmod", "rota",
                "rotv", "soundloop");
            ForActors(fewest: 4, "alphalerp", "morphmodex", "soundfade", "soundpitch", "stickto");
            ForActors(fewest: 5, "np");
            ForActors(fewest: 7, "colorlerp");
            ForActors(fewest: 12, "glowlerp");
            ForActors(fewest: 17, "beam");

            ForScene(fewest: 0, "displaydamage", "pauselevelmusic", "resumelevelmusic");
            ForScene(fewest: 1, "flashstyle", "soundcenter", "soundcenterstop");
            ForScene(fewest: 2, "flash", "gamevar", "masterfade", "soundcenterloop");
            ForScene(fewest: 3, "setambientcolor", "setambientdir");
            ForScene(fewest: 4, "soundcenterfade");
            ForScene(fewest: 7, "equake");
            ForSceneWithRestAsOne(
                "closewindow", "fog", "map", "pathtarget", "sequence", "sky", "target", "timescale");
        }

        /// <param name="name">In lower case.</param>
        public static bool TryGet(string name, out CommandRule rule) => RULES.TryGetValue(name, out rule);

        private static void ForActors(int fewest, params string[] names) =>
            Add(names, new CommandRule(false, fewest, false));

        private static void ForScene(int fewest, params string[] names) =>
            Add(names, new CommandRule(true, fewest, false));

        private static void ForSceneWithRestAsOne(params string[] names) => Add(names, new CommandRule(true, 1, true));

        private static void Add(string[] names, CommandRule rule)
        {
            foreach (string name in names)
            {
                RULES.Add(name, rule);
            }
        }
    }
}
