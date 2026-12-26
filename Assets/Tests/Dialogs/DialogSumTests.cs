using NUnit.Framework;

namespace Overdue.Tests
{
    /// <summary>What expressions come to, and what the names in them stand for.</summary>
    public sealed class DialogSumTests
    {
        private DialogStage stage;

        [SetUp]
        public void SetUp() => stage = new DialogStage();

        [TestCase(7f, "+", 2f, 9.0)]
        [TestCase(7f, "-", 2f, 5.0)]
        [TestCase(7f, "*", 2f, 14.0)]
        [TestCase(7f, "/", 2f, 3.5)]
        [TestCase(7f, "/", 0f, 0.0)]
        [TestCase(7f, ">", 2f, 1.0)]
        [TestCase(2f, ">", 2f, 0.0)]
        [TestCase(2f, "<", 7f, 1.0)]
        [TestCase(2f, "<", 2f, 0.0)]
        [TestCase(2f, ">=", 2f, 1.0)]
        [TestCase(1f, ">=", 2f, 0.0)]
        [TestCase(2f, "<=", 2f, 1.0)]
        [TestCase(3f, "<=", 2f, 0.0)]
        [TestCase(2f, "==", 2f, 1.0)]
        [TestCase(2f, "==", 3f, 0.0)]
        [TestCase(2f, "!=", 3f, 1.0)]
        [TestCase(2f, "!=", 2f, 0.0)]
        [TestCase(0f, "||", -3f, 1.0)]
        [TestCase(0f, "||", 0f, 0.0)]
        [TestCase(0.5f, "&&", -3f, 1.0)]
        [TestCase(0.5f, "&&", 0f, 0.0)]
        [TestCase(5f, "^^", 0f, 1.0)]
        [TestCase(5f, "^^", 3f, 0.0)]
        public void NumbersAreWorkedOut(float left, string sign, float right, double expected) =>
            Assert.That(Worth(new Sum(left, sign, right)), Is.EqualTo(expected));

        [Test]
        public void SumsStandInSums()
        {
            var sum = new Sum(new Sum(2, "+", 3), "*", new Sum(10, "-", new Sum(9, "/", 3)));

            Assert.That(Worth(sum), Is.EqualTo(35.0));
        }

        [TestCase("Red", "==", 1.0)]
        [TestCase("red", "==", 0.0)]
        [TestCase("Red", "!=", 0.0)]
        [TestCase("red", "!=", 1.0)]
        public void TextsAreTheSameOrNot(string other, string sign, double expected)
        {
            stage.Enter().Run.Set("colour$", "Red");

            Assert.That(Worth(new Sum("colour$", sign, new Written(other))), Is.EqualTo(expected));
        }

        [Test]
        public void ANameThatNobodyKnowsIs0AndEmpty()
        {
            stage.Enter();

            Assert.That(stage.Run.Number("nobody"), Is.EqualTo(0.0));
            Assert.That(stage.Run.Text("nobody$"), Is.EqualTo(string.Empty));
        }

        [Test]
        public void NamesCountWithoutCaseAndBlanks()
        {
            stage.Enter().Run.Set("Doors Open", 4);
            stage.Run.Set("Colour$", "blue");

            Assert.That(stage.Run.Number(" dOORS\t"), Is.EqualTo(4.0), "it ends before the first blank");
            Assert.That(stage.Run.Text(" cOLOUR$ "), Is.EqualTo("blue"));
        }

        [TestCase("12", 12.0)]
        [TestCase("-2.5", -2.5)]
        [TestCase("3rd", 3.0)]
        [TestCase("infinity", 0.0)]
        [TestCase("nan", 0.0)]
        public void ANameThatBeginsWithANumberIsThatNumber(string name, double expected)
        {
            stage.Enter();

            Assert.That(stage.Run.Number(name), Is.EqualTo(expected));
        }

        [Test]
        public void AnArrayKeepsItsElements()
        {
            stage.Enter().Run.Set("m[3]", 0.1);
            stage.Run.Set("at", 3.9);
            stage.Run.Set("A[9999]", 5);

            Assert.That(stage.Run.Number("M[$at$]"), Is.EqualTo((double)0.1f));
            Assert.That(stage.Run.Number("M[3 or so]"), Is.EqualTo((double)0.1f));
            Assert.That(stage.Story.Variables.Array('M')[3], Is.EqualTo(0.1f));
            Assert.That(stage.Run.Number("A[9999]"), Is.EqualTo(5.0));
        }

        [TestCase("M[256]")]
        [TestCase("M[-1]")]
        [TestCase("A[10000]")]
        public void NothingLiesOutsideAnArray(string element)
        {
            stage.Enter().Run.Set(element, 5);

            Assert.That(stage.Run.Number(element), Is.EqualTo(0.0));
            Assert.That(stage.Story.Variables.Numbers, Is.Empty);
        }

        [Test]
        public void TheClocksCanBeAsked()
        {
            stage.Story.Played = 1000;
            stage.Story.PlayedInBattles = 70;
            stage.Enter();
            stage.Story.Played = 1500;

            Assert.That(stage.Run.Number("func_gametime"), Is.EqualTo(1500.0));
            Assert.That(stage.Run.Number("FUNC_timer"), Is.EqualTo(1500.0));
            Assert.That(stage.Run.Number("func_maptime"), Is.EqualTo(500.0));
            Assert.That(stage.Run.Number("func_battletime"), Is.EqualTo(70.0));
        }

        [Test]
        public void ThePointerCanBeAsked()
        {
            stage.Enter().Run.PointedAt = 17;
            stage.Pointer.Place = new System.Numerics.Vector2(100.9f, 30.2f);
            stage.Pointer.Step = new System.Numerics.Vector2(-3.7f, 2.9f);
            stage.Pointer.Buttons = 3;

            Assert.That(stage.Run.Number("func_cursorentity"), Is.EqualTo(17.0));
            Assert.That(stage.Run.Number("func_mousex"), Is.EqualTo(100.0));
            Assert.That(stage.Run.Number("func_mousey"), Is.EqualTo(30.0));
            Assert.That(stage.Run.Number("func_mousedx"), Is.EqualTo(-3.0));
            Assert.That(stage.Run.Number("func_mousedy"), Is.EqualTo(2.0));
            Assert.That(stage.Run.Number("func_mouseb"), Is.EqualTo(3.0));
        }

        [Test]
        public void SettingsCanBeAsked()
        {
            stage.Set("kidz", 1);
            stage.Set("loudness", 0.5f);
            stage.Enter();

            Assert.That(stage.Run.Number("kidz"), Is.EqualTo(1.0));
            Assert.That(stage.Run.Number("func_cvar[loudness]"), Is.EqualTo(0.5));
        }

        [Test]
        public void AVariableComesBeforeANameThatStandsForSomething()
        {
            stage.Enter().Run.Set("func_mouseb", 9);
            stage.Pointer.Buttons = 3;

            Assert.That(stage.Run.Number("func_mouseb"), Is.EqualTo(9.0));
            stage.Run.Set("func_mouseb", 0);
            Assert.That(stage.Run.Number("func_mouseb"), Is.EqualTo(3.0), "0 is as good as no variable");
        }

        [Test]
        public void ARandomNumberIsDrawnAnewAndCannotBeSet()
        {
            stage.Enter().Run.Set("random", 1000);
            double lowest = 100, highest = 0;
            for (int turn = 0; turn < 500; turn++)
            {
                double drawn = stage.Run.Number("random");
                lowest = System.Math.Min(lowest, drawn);
                highest = System.Math.Max(highest, drawn);
            }

            Assert.That(lowest, Is.InRange(0.0, 5.0));
            Assert.That(highest, Is.InRange(95.0, 100.0));
            Assert.That(stage.Story.Variables.Numbers, Is.Empty);
        }

        [Test]
        public void BothSidesAreAlwaysWorkedOut()
        {
            var dice = new Overdue.Chance.Dice(DialogStage.SEED);
            dice.Share();
            double second = dice.Share() * 100.0;

            var sum = new Sum(new Sum(new Sum(0, "&&", "random"), "||", 0), "+", "random");

            Assert.That(Worth(sum), Is.EqualTo((double)(float)second));
        }

        [TestCase("func_mod[17,5]", 2.0)]
        [TestCase("func_mod[-17.9,5]", -2.0)]
        [TestCase("func_mod[17,0]", 0.0)]
        [TestCase("func_div[17,5]", 3.0)]
        [TestCase("func_div[-17,5]", -3.0)]
        [TestCase("func_div[17,0.5]", 0.0)]
        [TestCase("func_drand[4,4]", 4.0)]
        [TestCase("func_drand[9,4]", 9.0)]
        [TestCase("func_trunc[-1.5]", -2.0)]
        [TestCase("func_trunc[1.5]", 1.0)]
        [TestCase("func_ceil[-1.5]", -1.0)]
        [TestCase("func_ceil[1.5]", 2.0)]
        [TestCase("func_abs[-3]", 3.0)]
        [TestCase("func_pow[2,10]", 1024.0)]
        [TestCase("func_sqrt[49]", 7.0)]
        [TestCase("func_sqrt[-49]", -7.0)]
        [TestCase("func_dsin[30]", 0.5)]
        [TestCase("func_dcos[180]", -1.0)]
        [TestCase("FUNC_ABS[ -3 ]", 3.0)]
        [TestCase("func_abs", 0.0)]
        [TestCase("func_abs [-3]", 0.0)]
        public void AFunctionIsWorkedOut(string name, double expected)
        {
            stage.Enter();

            Assert.That(stage.Run.Number(name), Is.EqualTo(expected).Within(1e-6));
        }

        [Test]
        public void AFunctionTakesNames()
        {
            stage.Enter().Run.Set("many", 23);
            stage.Run.Set("which", 2);
            stage.Run.Set("M[2]", 7);
            stage.Run.Set("code$", "42 apples");

            Assert.That(stage.Run.Number("func_mod[many,M[$which$]]"), Is.EqualTo(2.0));
            Assert.That(stage.Run.Number("func_abs[-$many$]"), Is.EqualTo(23.0));
            Assert.That(stage.Run.Number("func_atof[code$]"), Is.EqualTo(42.0));
        }

        [Test]
        public void BothEndsAreDrawnToo()
        {
            stage.Enter();
            var drawn = new int[6];
            for (int turn = 0; turn < 600; turn++)
            {
                drawn[(int)stage.Run.Number("func_drand[2,4]")]++;
            }

            Assert.That(drawn[2] + drawn[3] + drawn[4], Is.EqualTo(600));
            Assert.That(new[] { drawn[2], drawn[3], drawn[4] }, Has.All.InRange(120, 280));
        }

        // Within a file the sum has the type of a number of its own; "worth" is a variable like others.
        private double Worth(object expression)
        {
            stage.Level.Switch("1:9000", Command.Set("worth", expression));
            stage.Enter().Do("1:9000");
            return stage.Run.Number("worth");
        }
    }
}
