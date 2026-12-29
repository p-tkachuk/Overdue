using System.Linq;
using NUnit.Framework;
using Overdue.App;

namespace Overdue.Tests
{
    /// <summary>The program compiles itself as it begins, so that no frame waits for it.</summary>
    public sealed class CompiledAheadTests
    {
        // There are some twenty thousand.
        private const int MANY = 10000;

        [Test]
        public void EveryMethodOfTheProgramCanBeCompiledBeforeItIsCalled()
        {
            using var compiled = new CompiledAhead(CompiledAhead.OfTheProgram());
            compiled.Finish();
            Assert.That(compiled.Failed, Is.Zero);
            Assert.That(compiled.Compiled, Is.GreaterThan(MANY));
        }

        [Test]
        public void TheTestsAreNoneOfTheProgram()
        {
            string[] names = CompiledAhead.OfTheProgram().Select(one => one.GetName().Name).ToArray();
            Assert.That(names, Has.Member("Overdue.Play").And.Member("Overdue.App").And.Member("Overdue.Unity.Levels"));
            Assert.That(names, Has.None.Contains("Tests"));
        }
    }
}
