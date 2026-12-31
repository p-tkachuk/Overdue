using NUnit.Framework;
using Overdue.Tools.Release;

namespace Overdue.Tests
{
    /// <summary>How builds are numbered.</summary>
    public sealed class BuildNumberTests
    {
        [TestCase("1.0")]
        [TestCase("1.0.119")]
        public void ABuildHasTheProjectsTwoNumbersAndThenThatOfItsCommits(string version)
        {
            Assert.That(BuildNumber.Of(version, 120), Is.EqualTo("1.0.120"));
        }
    }
}
