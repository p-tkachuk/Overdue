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
        private readonly CommandText commandText;

        public Cutscene(ScriptHeading heading, ScriptPaths paths, CommandText commandText)
        {
            this.heading = heading;
            this.paths = paths;
            this.commandText = commandText;
        }

        public int Id => heading.Id;

        public string Title => heading.Title;

        public int Version => heading.Version;

        public bool HasInterrupt => heading.HasInterrupt;

        public IReadOnlyList<string> Warnings => heading.Warnings;

        public ICutscene Between(Body source, Body target, bool isSame) =>
            new Cutscene(heading, paths.WorkedOut(new BattleSides(source, target, isSame)), commandText);

        public IPlayback Play() => new Playback(paths, commandText);
    }
}
