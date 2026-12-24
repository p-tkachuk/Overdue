using System;
using System.Linq;
using System.Text.RegularExpressions;
using NUnit.Framework;

namespace Overdue.Tests
{
    /// <summary>What the design's rules ask of the source files.</summary>
    public sealed class SourceTests
    {
        private const int MOST_LINES = 400;

        // It came finished, before the rule.
        private const string EXCEPTION = "Tests/Cutscenes/CutsceneTests.cs";

        [Test]
        public void NoClassIsSpreadOverFiles()
        {
            var spread = new Regex(@"\bpartial\s+(class|struct|interface)\b");

            Assert.That(ProjectFiles.Find(".cs").Where(file => spread.IsMatch(file.Text)).Select(file => file.Path),
                Is.Empty);
        }

        [Test]
        public void NoFileIsTooLongToBeReadWhole()
        {
            Assert.That(
                ProjectFiles.Find(".cs")
                    .Where(file => !file.Path.StartsWith("Contracts/", StringComparison.Ordinal) && file.Path != EXCEPTION)
                    .Select(file => (file.Path, Lines: file.Text.TrimEnd().Split('\n').Length))
                    .Where(file => file.Lines > MOST_LINES),
                Is.Empty);
        }
    }
}
