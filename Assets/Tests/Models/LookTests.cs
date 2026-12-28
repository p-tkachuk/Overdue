using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Numerics;
using System.Text;
using NUnit.Framework;
using Overdue.Models;

namespace Overdue.Tests
{
    /// <summary>How the surfaces of a model are drawn.</summary>
    public sealed class LookTests
    {
        [Test]
        public void AModelByItselfHasThePicturesOfItsFolder()
        {
            Skin skin = Plain(new MadeUpGame(), "coat.bmp").Skins.Single();
            Pass pass = skin.Passes.Single();

            Assert.That(pass.Picture, Is.EqualTo("models/town/coat.bmp").IgnoreCase);
            Assert.That(skin.IsSorted, Is.False);
            IsUsual(pass);
        }

        [Test]
        public void APictureWithAlphaIsMixed()
        {
            var game = new MadeUpGame();
            game.Pictures.Add("models/town/coat.bmp", hasAlpha: false);
            game.Pictures.Add("models/town/glasses.tga", hasAlpha: true);
            ModelLook look = Plain(game, "coat.bmp", "glasses.tga");
            Pass pass = look.Skins[1].Passes.Single();

            Assert.That(look.Skins[0].Passes.Single().Blend, Is.EqualTo(Blend.Covers));
            Assert.That(look.Skins[1].IsSorted, Is.True);
            Assert.That(pass.Blend, Is.EqualTo(Blend.Mixes));
            Assert.That(pass.AlphaTest, Is.EqualTo(AlphaTest.AboveZero));
            Assert.That(pass.WritesDepth, Is.False);
            Assert.That(pass.Sides, Is.EqualTo(Sides.Front));
            Assert.That(pass.Light, Is.EqualTo(PassLight.Whole));
        }

        [Test]
        public void AModelByItselfHasOneLookWhateverIsAskedFor()
        {
            IModel model = new MadeUpGame().Read(MadeUpModel.Triangle());

            Assert.That(model.Look("SUIT", null), Is.Not.Null);
            Assert.That(model.Look("SUIT", null), Is.SameAs(model.Look(null, _ => true)));
        }

        [Test]
        public void APassSaysNothingAndIsAsUsual()
        {
            Skin skin = SkinOf("map models/clerk/suit");

            Assert.That(skin.IsSorted, Is.False);
            Assert.That(skin.Passes.Single().Picture, Is.EqualTo("models/clerk/suit").IgnoreCase);
            IsUsual(skin.Passes.Single());
        }

        [Test]
        public void APicturesNameCanBeInQuotesAndHaveBackslashes() =>
            Assert.That(PassOf("map \"models\\clerk\\best suit\"").Picture,
                Is.EqualTo("models/clerk/best suit").IgnoreCase);

        [Test]
        public void AClampedPictureIsNotRepeated() =>
            Assert.That(SkinOf("clampmap a").Passes.Single().IsRepeated, Is.False);

        [TestCase("blendmode none", Blend.Covers, AlphaTest.None, true)]
        [TestCase("blendmode normal", Blend.Mixes, AlphaTest.AboveZero, false)]
        [TestCase("blendmode add", Blend.Adds, AlphaTest.AboveZero, false)]
        [TestCase("blendmode multiply", Blend.Multiplies, AlphaTest.None, false)]
        [TestCase("alphafunc ge128\nblendmode add", Blend.Adds, AlphaTest.HalfOrMore, false)]
        [TestCase("blendmode normal\ndepthwrite 1", Blend.Mixes, AlphaTest.AboveZero, true)]
        public void ABlendGoesWithAlphaAndDepth(string lines, Blend blend, AlphaTest test, bool writes)
        {
            Pass pass = PassOf("map a\n" + lines);

            Assert.That(pass.Blend, Is.EqualTo(blend));
            Assert.That(pass.AlphaTest, Is.EqualTo(test));
            Assert.That(pass.WritesDepth, Is.EqualTo(writes));
        }

        [TestCase("alphafunc gt0", AlphaTest.AboveZero)]
        [TestCase("alphafunc ge128", AlphaTest.HalfOrMore)]
        [TestCase("alphafunc lt128", AlphaTest.BelowHalf)]
        public void AlphaIsTested(string line, AlphaTest expected) =>
            Assert.That(PassOf("map a\n" + line).AlphaTest, Is.EqualTo(expected));

        [TestCase("depthfunc less", DepthTest.InFront)]
        [TestCase("depthfunc equal", DepthTest.Same)]
        public void DepthIsTested(string line, DepthTest expected) =>
            Assert.That(PassOf("map a\n" + line).DepthTest, Is.EqualTo(expected));

        [TestCase("cull front", Sides.Front)]
        [TestCase("cull back", Sides.Back)]
        [TestCase("cull disable", Sides.Both)]
        public void SidesAreSeen(string line, Sides expected) =>
            Assert.That(PassOf("map a\n" + line).Sides, Is.EqualTo(expected));

        [TestCase("rgbgen identity", PassLight.None)]
        [TestCase("rgbgen ambient", PassLight.WithoutLamp)]
        [TestCase("rgbgen diffusezero", PassLight.LampAlone)]
        public void LightIsTaken(string line, PassLight expected) =>
            Assert.That(PassOf("map a\n" + line).Light, Is.EqualTo(expected));

        [TestCase("uvgen sphere", Layout.Ball)]
        [TestCase("uvgen parabxpos", Layout.HalfAhead)]
        [TestCase("uvgen parabxneg", Layout.HalfBehind)]
        public void PicturesAreLaid(string line, Layout expected) =>
            Assert.That(PassOf("map a\n" + line).Layout, Is.EqualTo(expected));

        [Test]
        public void APictureDrifts() =>
            Assert.That(PassOf("map a\nuvmod scroll 0.25 -1.5").Drift, Is.EqualTo(new Vector2(0.25f, -1.5f)));

        [Test]
        public void ADriftHasADecimalPointInEveryLanguage() => MadeUpGame.WithDecimalCommas(() =>
            Assert.That(PassOf("map a\nuvmod scroll .25 -1.5").Drift, Is.EqualTo(new Vector2(0.25f, -1.5f))));

        [TestCase("pass { map a } pass { map b; blendmode add }", false)]
        [TestCase("pass { map a; blendmode add } pass { map b; blendmode multiply }", true)]
        [TestCase("sort blend; pass { map a }", true)]
        [TestCase("sort opaque; pass { map a; blendmode normal }", false)]
        public void ASkinIsSortedWhenNothingCoversOrItSaysSo(string skin, bool expected) =>
            Assert.That(LookOf($"profile {{ skin {{ {skin} }} }}").Skins.Single().IsSorted, Is.EqualTo(expected));

        [Test]
        public void PassesKeepTheirOrder() =>
            Assert.That(LookOf("profile { skin { pass { map a } pass { map b } pass { map a } } }").Skins.Single()
                .Passes
                .Select(pass => pass.Picture), Is.EqualTo(new[] { "a", "b", "a" }).IgnoreCase);

        [Test]
        public void ASurfaceWithoutASkinHasTheFirst()
        {
            ModelLook look = LookOf("profile { skin { pass { map a } } skin { pass { map b } } }", surfaces: 4);

            Assert.That(look.Skins.Select(skin => skin.Passes.Single().Picture),
                Is.EqualTo(new[] { "a", "b", "a", "a" }).IgnoreCase);
        }

        [Test]
        public void CommentsAndLinesOfTheSecondPieceSayNothing()
        {
            IModel model = new MadeUpGame().ReadText(
                "# a suit { and a hat\nheadtri 0 1 2\n\nprofile\n{\n\t# map b\n"
                + "\tskin\n\t{\n\tpass\n\t{\n\tmap a\n\t}\n\t}\n}\n"
                + "$SOUP:18:18:0\n&0123456789 profile\n");

            Assert.That(model.Look(null, null).Skins.Single().Passes.Single().Picture, Is.EqualTo("a").IgnoreCase);
        }

        [TestCase("SUIT", "suit")]
        [TestCase("BATH", "bath")]
        [TestCase("suit", "usual")]
        [TestCase("NONE", "usual")]
        [TestCase("DFLT", "usual")]
        public void ALookIsAskedForByItsName(string name, string picture)
        {
            IModel model = Wardrobe();

            Assert.That(PictureOf(model.Look(name, _ => true)), Is.EqualTo(picture).IgnoreCase);
            Assert.That(model.Look(name, null), Is.SameAs(model.Look(name, null)));
        }

        [TestCase("$is_sunday == 1", "suit")]
        [TestCase("$is_wet", "bath")]
        [TestCase("", "usual")]
        public void WithoutANameTheFirstWhoseConditionHoldsIsTaken(string holding, string picture) =>
            Assert.That(PictureOf(Wardrobe().Look(null, condition => condition == holding)),
                Is.EqualTo(picture).IgnoreCase);

        [Test]
        public void OfTwoConditionsThatHoldTheFirstIsTaken() =>
            Assert.That(PictureOf(Wardrobe().Look(null, _ => true)), Is.EqualTo("suit").IgnoreCase);

        [Test]
        public void ConditionsAreAskedAnewEachTime()
        {
            IModel model = Wardrobe();
            bool isSunday = false;
            bool Holds(string condition) => isSunday && condition == "$is_sunday == 1";

            Assert.That(PictureOf(model.Look(null, Holds)), Is.EqualTo("usual").IgnoreCase);
            isSunday = true;
            Assert.That(PictureOf(model.Look(null, Holds)), Is.EqualTo("suit").IgnoreCase);
        }

        [Test]
        public void ATextWithoutALookIsNotToBeSeen() =>
            Assert.That(new MadeUpGame().ReadText("headtri 0 1 2\n").Look(null, null), Is.Null);

        [Test]
        public void ATextHasTheShapeOfItsModel()
        {
            IModel model = new MadeUpGame().ReadText(Lines("profile { skin { pass { map a } } }"));

            Assert.That(model.PlaceCount, Is.EqualTo(3));
            Assert.That(model.Sequences.Single().Name, Is.EqualTo("still_a"));
        }

        [TestCase("profile { skin { pass { map a; shine 3 } } }")]
        [TestCase("profile { skin { pass { map a; blendmode often } } }")]
        [TestCase("profile { skin { pass { } } }")]
        [TestCase("profile { map a }")]
        [TestCase("profile { skin { pass { map a } } } }")]
        [TestCase("basemodel=models/clerk/clerk.md2")]
        public void AWordThatDoesNotBelongIsDamage(string text) =>
            Assert.Throws<InvalidDataException>(() => new MadeUpGame().ReadText(Lines(text)));

        [Test]
        public void TheModelOfATextCanBeWrittenWithBackslashesAndInQuotes()
        {
            var game = new MadeUpGame();
            game.Files.All[MadeUpGame.PATH] = MadeUpModel.Triangle().ToFile();
            game.Files.All["models/quoted.mda"] = Encoding.ASCII.GetBytes(
                "MDA1\nbasemodel \"" + MadeUpGame.PATH.Replace('/', '\\') + "\"\n");

            Assert.That(game.Models.Read("models/quoted.mda").PlaceCount, Is.EqualTo(3));
        }

        [Test]
        public void ATextWhoseModelIsNotThereIsDamage()
        {
            var game = new MadeUpGame();
            game.Files.All["models/lost.mda"] =
                Encoding.ASCII.GetBytes("MDA1\nbasemodel models/town/lost.md2\n");

            Assert.Throws<InvalidDataException>(() => game.Models.Read("models/lost.mda"));
        }

        [Test]
        public void AskingForANamedLookMakesNoGarbage()
        {
            IModel model = Wardrobe();
            model.Look("SUIT", null);
            long before = GC.GetAllocatedBytesForCurrentThread();
            for (int round = 0; round < 1000; round++)
            {
                model.Look("SUIT", null);
            }

            Assert.That(GC.GetAllocatedBytesForCurrentThread() - before, Is.LessThan(1000));
        }

        [Test]
        public void ItTellsTheNamesOfItsLooks()
        {
            Assert.That(Wardrobe().LookNames, Is.EqualTo(new[] { "DFLT", "SUIT", "BATH" }));
            Assert.That(new MadeUpGame().Read(MadeUpModel.Triangle()).LookNames, Is.Empty);
        }

        private static IModel Wardrobe() => new MadeUpGame().ReadText(Lines(
            "profile { skin { pass { map usual } } } "
            + "profile SUIT { evaluate \"$is_sunday == 1\"; skin { pass { map suit } } } "
            + "profile BATH { evaluate \"$is_wet\"; skin { pass { map bath } } }"));

        private static string PictureOf(ModelLook look) => look.Skins.Single().Passes.Single().Picture;

        private static ModelLook Plain(MadeUpGame game, params string[] pictures)
        {
            MadeUpModel made = MadeUpModel.Triangle();
            made.Surfaces.Clear();
            foreach (string picture in pictures)
            {
                made.Surfaces.Add(new MadeUpSurface(picture).Strip((0, 0, 0), (1, 1, 0), (2, 0, 1)));
            }

            return game.Read(made).Look(null, null);
        }

        private static Pass PassOf(string lines) => SkinOf(lines).Passes.Single();

        private static Skin SkinOf(string lines) =>
            new MadeUpGame().ReadText("profile\n{\nskin\n{\npass\n{\n" + lines + "\n}\n}\n}\n")
                .Look(null, null).Skins.Single();

        private static ModelLook LookOf(string text, int surfaces = 1) =>
            new MadeUpGame().ReadText(Lines(text), surfaces).Look(null, null);

        // Brackets, "skin" and "pass" get lines of their own, and ";" ends one.
        private static string Lines(string text)
        {
            var lines = new List<string>();
            foreach (string word in text.Replace(";", " ; ").Split(' ', StringSplitOptions.RemoveEmptyEntries))
            {
                bool isAlone = word == "{" || word == "}" || word == "skin" || word == "pass";
                if (isAlone || word == ";" || word == "profile" || lines.Count == 0 || lines[^1].Length == 0)
                {
                    lines.Add(word == ";" ? string.Empty : word);
                    if (isAlone)
                    {
                        lines.Add(string.Empty);
                    }
                }
                else
                {
                    lines[^1] += " " + word;
                }
            }

            return string.Join("\n", lines) + "\n";
        }

        private static void IsUsual(Pass pass)
        {
            Assert.That(pass.Blend, Is.EqualTo(Blend.Covers));
            Assert.That(pass.AlphaTest, Is.EqualTo(AlphaTest.None));
            Assert.That(pass.DepthTest, Is.EqualTo(DepthTest.NotBehind));
            Assert.That(pass.WritesDepth, Is.True);
            Assert.That(pass.Sides, Is.EqualTo(Sides.Front));
            Assert.That(pass.Light, Is.EqualTo(PassLight.Whole));
            Assert.That(pass.Layout, Is.EqualTo(Layout.Corners));
            Assert.That(pass.IsRepeated, Is.True);
            Assert.That(pass.Drift, Is.EqualTo(Vector2.Zero));
        }
    }
}
