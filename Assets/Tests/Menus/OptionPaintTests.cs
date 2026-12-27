using System;
using System.Linq;
using NUnit.Framework;

namespace Overdue.Tests
{
    /// <summary>What the page paints under its controls and over them.</summary>
    [TestFixture]
    public sealed class OptionPaintTests
    {
        private const string GAME = "GameOptions", VIDEO = "VideoOptions", AUDIO = "AudioOptions";
        private const string ROUND_ALL = "panel 208,255 size 406,202";
        private const string HEAD = "fill 208,255 614,279: 48 48 48 255";

        private OptionStage stage;

        [SetUp]
        public void SetUp() => stage = new OptionStage().Open();

        [Test]
        public void WithoutAColumnThereAreHeadAndColumns()
        {
            Assert.That(stage.Under(), Is.EqualTo(new[] { ROUND_ALL, HEAD }.Concat(Columns(-1, "", true))));
            Assert.That(stage.Over(), Is.Empty);
        }

        [TestCase(0, GAME, "fs_config")]
        [TestCase(1, VIDEO, "fs_video")]
        [TestCase(2, AUDIO, "fs_audio")]
        public void AColumnHasItsNameAndItsPicture(int number, string name, string picture)
        {
            stage.PointAt(name);

            Assert.That(stage.Under(), Is.EqualTo(new[] { ROUND_ALL, HEAD }.Concat(Columns(number, " chosen", true))
                .Concat(new[]
                {
                    $"line _main12 {427 - name.Length * 3},260: {name}", "panel 395,289 size 217,166",
                    $"picture {picture}.tga 395,289 size 217,166: white",
                })));
        }

        [TestCase("ExploreMode", "fs_explore")]
        [TestCase("InteractiveMode", "fs_interactive")]
        public void AViewIsToldOfWhileHePointsAtItsButton(string name, string picture)
        {
            stage.PointAt(GAME);
            stage.PointAt(name);
            string[] told =
            {
                $"picture {picture}.tga 395,289 size 217,166: white",
                $"flow anoxthin 223,294 from 223 to 382: {name}Text",
            };
            Assert.That(stage.Under().Reverse().Take(2).Reverse(), Is.EqualTo(told));

            stage.Board.PointedAt = null;
            Assert.That(stage.WithKeys, Is.EqualTo(name));

            Assert.That(stage.Under().Last(), Does.StartWith("picture fs_config.tga"), "it only has the keys");
        }

        [Test]
        public void ColumnsHaveNoPicturesWhenNothingIsFancy()
        {
            stage.Settings.PutOnly("u_usefancy2dgraphics", 0f);
            stage.Settings.PutOnly("usefancy2dgraphics", 1f);

            Assert.That(stage.Under().Skip(2), Is.EqualTo(Columns(-1, "", false)));
        }

        [TestCase(GAME, 1f, "line _anox6 238,175: SavePoints; line _anox6 223,210: SubtitleOptions")]
        [TestCase(VIDEO, 1f, "line _anox6 360,72: ResolutionOptions; line _anox6 372,158: WindowOptions; "
            + "line _anox6 360,201: FancyMenuGraphics")]
        [TestCase(VIDEO, 2f, "line _anox6 342,72: ResolutionOptionsMarked; line _anox6 354,158: WindowOptionsMarked; "
            + "line _anox6 360,201: FancyMenuGraphics")]
        [TestCase(AUDIO, 1f, "line _anox6 500,192: Text3dSoundOptions")]
        public void CaptionsStandOverTheirButtons(string column, float inUse, string captions)
        {
            stage.Settings.Put("u_gl_mode", 1f);
            stage.Settings.Put("u_vid_fullscreen", 1f);
            stage.Settings.PutOnly("gl_mode", inUse);
            stage.Settings.PutOnly("vid_fullscreen", inUse);

            stage.PointAt(column);

            Assert.That(string.Join("; ", stage.Over()), Is.EqualTo(captions));
        }

        [Test]
        public void TheSetupOfTheKeysHasItsOwn()
        {
            stage.OpenSetup("ConfigureKeyboard");

            Assert.That(stage.Under(), Is.EqualTo(new[] { ROUND_ALL, "fill 208,255 614,284: 48 48 48 255" }
                .Concat(Columns(-1, " dim", true))
                .Concat(new[] { "line _main12 375,266: ControlSetup", "panel 208,300 size 406,140  lit" })));
            Assert.That(stage.Over(), Is.Empty);

            stage.PointAt("Accept");
            stage.PointAt("Cancel");
            Assert.That(stage.Under().Last(), Is.EqualTo("panel 208,300 size 406,140 "), "the list has no keys now");
        }

        [TestCase("ExploreMode", 363)]
        [TestCase("InteractiveMode", 351)]
        public void TheSetupsOfTheViewHaveTheirOwn(string name, int x)
        {
            stage.OpenSetup(name);

            Assert.That(stage.Under(), Is.EqualTo(new[] { ROUND_ALL, HEAD }.Concat(Columns(-1, " dim", true))
                .Concat(new[]
                {
                    $"line _main12 {x},260: {name}Setup", "line _anox10 467,279: CameraSettings",
                    "line _anox10 299,279: MouseSetup",
                })));
            Assert.That(stage.Over(), Is.EqualTo(new[] { "line _anox6 260,352: Inv" }));
        }

        [Test]
        public void WithoutItsFontsNothingIsWritten()
        {
            stage.Painter.HasFonts = false;
            stage.PointAt(GAME);
            stage.PointAt("ExploreMode");
            Assert.That(stage.Over(), Is.Empty);
            Assert.That(stage.Under().Last(), Is.EqualTo("picture fs_explore.tga 395,275 size 217,180: white"));

            foreach (string name in new[] { "ConfigureKeyboard", "InteractiveMode" })
            {
                stage.OpenSetup(name);
                Assert.That(stage.Under().Concat(stage.Over()).Any(one => one.StartsWith("line")), Is.False);
            }
        }

        // The three columns with their pictures, then their names. Below 0 all look the same.
        private static string[] Columns(int number, string look, bool isFancy)
        {
            string[] names = { GAME, VIDEO, AUDIO };
            string Look(int at) => number < 0 || number == at ? look : string.Empty;
            string Place(int at) => $"{208 + 143 * at},30";
            string Picture(int at) => isFancy ? $"picture {(at + 1) % 3}" : "no picture";
            return Enumerable.Range(0, 3).Select(at => $"column {Place(at)} size 120,220 {Picture(at)}{Look(at)}")
                .Concat(Enumerable.Range(0, 3).Select(at => $"name {names[at]} {Place(at)}{Look(at)}")).ToArray();
        }
    }
}
