using NUnit.Framework;

namespace Overdue.Tests
{
    /// <summary>Keys that are bound by their numbers, as a save knows them.</summary>
    public sealed class KeyNumberTests
    {
        private const int H = 'h', F1 = 135;

        private MadeUpProgram program;

        [SetUp]
        public void Begin() => program = new MadeUpProgram().For("somebody");

        [TearDown]
        public void End() => program.Dispose();

        [Test]
        public void ANumberIsAsGoodAsAName()
        {
            program.Run("bind h test; bind j test");

            program.Keys.Bind(F1, "test one");
            program.Keys.Bind(H, "");

            Assert.That(program.Line("F1"), Is.EqualTo("test one"));
            Assert.That(program.Line("h"), Is.Empty);
            Assert.That(program.Line("j"), Is.EqualTo("test"));
        }

        [Test]
        public void ItIsBoundInTheSetInUse()
        {
            program.Run("bind h test");
            program.Keys.Push();

            program.Keys.Bind(H, "test_b");

            Assert.That((program.Keys.Line(0, H), program.Keys.Line(1, H)), Is.EqualTo(("test", "test_b")));
        }

        [Test]
        public void ThePlayersKeysStay()
        {
            program.Keys.Choose("+forward", new[] { "h" });

            program.Keys.Bind(H, "test");
            Assert.That(program.Keys.KeysOf("+forward"), Does.Contain("h").IgnoreCase);

            program.Keys.Restore();
            Assert.That(program.Line("h"), Is.EqualTo("+forward"));
        }

        [TestCase(-1)]
        [TestCase(256)]
        public void ANumberOfNoKeyDoesNothing(int key) =>
            Assert.That(() => program.Keys.Bind(key, "test"), Throws.Nothing);
    }
}
