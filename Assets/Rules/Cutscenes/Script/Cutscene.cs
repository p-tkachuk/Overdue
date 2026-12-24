using System.Collections.Generic;

namespace Overdue.Cutscenes
{
    /// <summary>What a script file says besides its paths.</summary>
    internal sealed class ScriptHeading
    {
        public int Id { get; set; }

        public string Title { get; set; } = "";

        public int Version { get; set; }

        public bool HasInterrupt { get; set; }

        public List<string> Warnings { get; } = new List<string>();
    }

    internal sealed class Cutscene : ICutscene
    {
        private readonly ScriptHeading heading;
        private readonly ScriptPaths paths;

        public Cutscene(ScriptHeading heading, ScriptPaths paths)
        {
            this.heading = heading;
            this.paths = paths;
        }

        public int Id => heading.Id;

        public string Title => heading.Title;

        public int Version => heading.Version;

        public bool HasInterrupt => heading.HasInterrupt;

        public IReadOnlyList<string> Warnings => heading.Warnings;

        public ICutscene Between(Body source, Body target, bool isSame) =>
            new Cutscene(heading, paths.WorkedOut(new BattleSides(source, target, isSame)));

        public IPlayback Play() => new Playback(paths);
    }
}
