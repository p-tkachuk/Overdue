using System.Linq;
using System.Numerics;
using NUnit.Framework;
using Overdue.Models;

namespace Overdue.Tests
{
    /// <summary>How models with bones are drawn, where they stand, and their faces and spots.</summary>
    public sealed class BoneLookTests
    {
        private const float NEAR = 1e-3f;

        [Test]
        public void SurfacesHaveTheirTrianglesAndPictures()
        {
            IModel model = new MadeUpGame().Read(TwoSurfaces());
            ModelCorner corner = model.Surfaces[0].Corners.Single(one => one.Place == 1);

            Assert.That(MadeUpGame.TrianglesOf(model.Surfaces[0]), Is.EqualTo(new[] { "0 1 2" }));
            Assert.That(MadeUpGame.TrianglesOf(model.Surfaces[1]), Is.EqualTo(new[] { "0 2 1", "0 1 2" }));
            Assert.That(corner.OnPicture, Is.EqualTo(new Vector2(1, 0)));
            Assert.That(corner.Alpha, Is.EqualTo(1f));
            Assert.That(corner.Color, Is.Null);
            Assert.That(model.Look(null, null).Skins.Select(skin => skin.Passes.Single().Picture),
                Is.EqualTo(new[] { "models/town/chain.bmp", "models/town/rivet.tga" }).IgnoreCase);
        }

        [Test]
        public void WithoutColouredCornersItIsSolidAndDrawnAgainByTheAlphaOfTheThing()
        {
            var game = new MadeUpGame();
            game.Pictures.Add("models/town/chain.bmp", hasAlpha: true);
            IModel model = game.Read(new MadeUpBones());
            Skin skin = model.Look("SUIT", null).Skins.Single();
            Pass first = skin.Passes.Single();

            Assert.That(model.Look(null, null), Is.SameAs(model.Look("SUIT", null)));
            Assert.That(skin.IsSorted, Is.False);
            Assert.That(first.Blend, Is.EqualTo(Blend.Covers));
            Assert.That(first.TakesThingsAlpha, Is.False);
            IsAsUsual(first, PassLight.WithoutLamp, writesDepth: true);
            IsDrawnAgain(skin, takesThingsAlpha: true);
        }

        [Test]
        public void WithColouredCornersItIsMixedTwice()
        {
            MadeUpBones made = Coloured();
            Skin skin = new MadeUpGame().Read(made).Look(null, null).Skins.Single();
            Pass first = skin.Passes.Single();

            Assert.That(skin.IsSorted, Is.False);
            Assert.That(first.Blend, Is.EqualTo(Blend.Mixes));
            Assert.That(first.TakesThingsAlpha, Is.False);
            IsAsUsual(first, PassLight.WithoutLamp, writesDepth: true);
            IsDrawnAgain(skin, takesThingsAlpha: false);
        }

        [Test]
        public void ACornerHasAColourOfItsOwnOrTakesTheLight()
        {
            ModelSurface surface = new MadeUpGame().Read(Coloured()).Surfaces[0];
            ModelCorner Corner(int place) => surface.Corners.Single(one => one.Place == place);

            Assert.That(Corner(0).Color, Is.Null);
            Assert.That(Corner(0).Alpha, Is.EqualTo(0.2f).Within(NEAR));
            Assert.That(Corner(1).Color, Is.EqualTo(new Vector3(1f, 0f, 0.6f)));
            Assert.That(Corner(1).Alpha, Is.EqualTo(1f));
            Assert.That(Corner(2).Color, Is.EqualTo(Vector3.Zero));
            Assert.That(Corner(2).Alpha, Is.EqualTo(0f));
        }

        [Test]
        public void CornersWithDifferentColoursAreNotTheSame()
        {
            MadeUpBones made = Coloured();
            made.Triangles.Add(made.Triangles[0]);
            made.Surfaces[0] = 2;
            made.Colors.AddRange(new[] { (51, 102, 229, 51), (255, 0, 153, 254), (0, 0, 0, 0) });

            Assert.That(new MadeUpGame().Read(made).Surfaces[0].Corners.Count, Is.EqualTo(4));
        }

        [Test]
        public void ItsScaleHasXAndYExchanged()
        {
            var stance = new Stance(new Vector3(100, 0, 0), new Vector3(0, 90, 0), new Vector3(2, 3, 4), Vector3.UnitZ);
            Standing standing = new MadeUpGame().Read(new MadeUpBones()).Stand(stance, new Moment(0));

            Near(standing.InMap(new Vector3(1, 0, 0)), new Vector3(100, 3, 1));
            Near(standing.InMap(new Vector3(0, 1, 1)), new Vector3(98, 0, 5));
        }

        [Test]
        public void ASpotIsATriangleOfTheTable()
        {
            MadeUpBones made = TwoSurfaces();
            made.Spots.Add(("hook", 1));
            IModel model = new MadeUpGame().Read(made);
            Standing standing = model.Stand(new Stance(Vector3.Zero, Vector3.Zero, Vector3.One), new Moment(0));

            Assert.That(model.TryFindSpot("HOOK", out int hook), Is.True);
            Assert.That(hook, Is.EqualTo(1));
            Assert.That(model.TryFindSpot("#2", out int last), Is.True);
            Assert.That(last, Is.EqualTo(2));
            Assert.That(model.TryFindSpot("#3", out _), Is.False);
            Spot spot = model.SpotAt(hook, new Moment(0), standing);
            Near(spot.First, Vector3.Zero);
            Near(spot.Second, new Vector3(0, 0, 10));
            Near(spot.Third, new Vector3(0, 10, 0));
        }

        [Test]
        public void BetweenTwoFramesASpotIsMixed()
        {
            var made = new MadeUpBones();
            made.Sequences[0] = ("talk_a", 0, 1);
            made.Frames.Add(new[] { new MadeUpPose(new Vector3(0, 8, 0)), new MadeUpPose() });
            IModel model = new MadeUpGame().Read(made);
            Spot spot = model.SpotAt(
                0, new Moment(0, 1, 0.25f), new Standing(Vector3.One, Quaternion.Identity, Vector3.Zero));

            Near(spot.First, new Vector3(0, 0, 2));
            Near(spot.Second, new Vector3(0, 10, 2));
        }

        [Test]
        public void AChannelMovesPlacesTowardsWhereItsShapeHasThem()
        {
            var made = new MadeUpBones();
            made.Shapes.Add(new[] { (1, new Vector3(10, 0, 8)) });
            made.Shapes.Add(new[] { (1, new Vector3(14, 0, 0)), (2, new Vector3(0, 10, 4)) });
            IModel model = new MadeUpGame().Read(made);
            Vector3[] places = MadeUpGame.PlacesOf(model, new Moment(0), (0, 0.5f), (1, 0.25f), (2, 1f));

            Assert.That(model.HasFace, Is.True);
            Assert.That(new MadeUpGame().Read(new MadeUpBones()).HasFace, Is.False);
            Near(places[0], Vector3.Zero);
            Near(places[1], new Vector3(-4, 11, 0));
            Near(places[2], new Vector3(-1, 0, 10));
        }

        [Test]
        public void AChannelBelowZeroMovesNothing()
        {
            var made = new MadeUpBones();
            made.Shapes.Add(new[] { (1, new Vector3(20, 0, 0)) });

            Near(MadeUpGame.PlacesOf(new MadeUpGame().Read(made), new Moment(0), (0, -1f))[1], new Vector3(0, 10, 0));
        }

        [Test]
        public void TheFaceIsTurnedWithItsBoneAndMixed()
        {
            var made = new MadeUpBones();
            made.Bones[0] = (-1, Matrix4x4.CreateTranslation(5, 5, 5));
            made.Sequences[0] = ("talk_a", 0, 1);
            made.Frames.Add(new[] { new MadeUpPose(), new MadeUpPose(new Vector3(9, 9, 9), new Vector3(0, 0, 90)) });
            made.Shapes.Add(new[] { (0, new Vector3(4, 0, 0)) });
            IModel model = new MadeUpGame().Read(made);
            var moment = new Moment(0, 1, 0.25f);

            // The move is (4, 0, 0) in the first frame and (0, 4, 0) in the second.
            Near(MadeUpGame.PlacesOf(model, moment, (0, 1f))[0] - MadeUpGame.PlacesOf(model, moment)[0],
                new Vector3(0, 3, 1));
        }

        [Test]
        public void TheFaceIsTurnedWithTheWholeModelToo()
        {
            var made = new MadeUpBones();
            made.Frames[0][0] = new MadeUpPose(new Vector3(7, 7, 7), new Vector3(0, 0, 90));
            made.Shapes.Add(new[] { (0, new Vector3(4, 0, 0)) });
            IModel model = new MadeUpGame().Read(made);

            // The move is turned from (4, 0, 0) to (0, 4, 0).
            Near(MadeUpGame.PlacesOf(model, new Moment(0), (0, 1f))[0]
                - MadeUpGame.PlacesOf(model, new Moment(0))[0], new Vector3(0, 0, 4));
        }

        [TestCase(Lighting.BY_MAP, 1f, 1f, 1f)]
        [TestCase(Lighting.BY_COLOR, 0.25f, 0.5f, 1f)]
        [TestCase(600, 0.6f, 0.6f, 0.6f)]
        public void OnesOwnLightIsWhiteForWhoIsLitByTheMap(int number, float red, float green, float blue)
        {
            IModelLights lights = ModelsUnderTest.CreateLights();
            var lighting = new Lighting(number, new Vector3(0.25f, 0.5f, 3f), new Lamp(Vector3.One, Vector3.UnitX));
            ModelLight light = lights.On(
                new Vector3(0.3f), new Stance(Vector3.Zero, Vector3.Zero, Vector3.One), lighting);
            var colors = new Vector3[2];
            lights.Shade(light, PassLight.Own, new[] { Vector3.UnitX, Vector3.UnitZ }, colors);

            foreach (Vector3 color in colors.Append(light.Own))
            {
                Assert.That(Vector3.Distance(color, new Vector3(red, green, blue)), Is.LessThan(0.01f));
            }
        }

        private static MadeUpBones Coloured()
        {
            var made = new MadeUpBones();
            made.Colors.AddRange(new[] { (51, 102, 229, 51), (255, 0, 153, 255), (0, 0, 0, 0) });
            return made;
        }

        private static MadeUpBones TwoSurfaces()
        {
            var made = new MadeUpBones();
            made.Pictures.Add("rivet.tga");
            made.Triangles.Add(new[] { (0, 0f, 0f), (2, 0f, 1f), (1, 1f, 0f) });
            made.Triangles.Add(new[] { (2, 0f, 1f), (0, 0f, 0f), (1, 1f, 0f) });
            made.Surfaces.Add(2);
            return made;
        }

        private static void IsDrawnAgain(Skin skin, bool takesThingsAlpha)
        {
            Pass again = skin.Again.Passes.Single();

            Assert.That(skin.Again.IsSorted, Is.True);
            Assert.That(skin.Again.Again, Is.Null);
            Assert.That(again.Picture, Is.EqualTo(skin.Passes[0].Picture));
            Assert.That(again.Blend, Is.EqualTo(Blend.Mixes));
            Assert.That(again.TakesThingsAlpha, Is.EqualTo(takesThingsAlpha));
            IsAsUsual(again, PassLight.Own, writesDepth: false);
        }

        private static void IsAsUsual(Pass pass, PassLight light, bool writesDepth)
        {
            Assert.That(pass.AlphaTest, Is.EqualTo(AlphaTest.None));
            Assert.That(pass.DepthTest, Is.EqualTo(DepthTest.NotBehind));
            Assert.That(pass.WritesDepth, Is.EqualTo(writesDepth));
            Assert.That(pass.Sides, Is.EqualTo(Sides.Front));
            Assert.That(pass.Light, Is.EqualTo(light));
            Assert.That(pass.Layout, Is.EqualTo(Layout.Corners));
            Assert.That(pass.IsRepeated, Is.True);
            Assert.That(pass.Drift, Is.EqualTo(Vector2.Zero));
        }

        private static void Near(Vector3 actual, Vector3 expected) =>
            Assert.That(Vector3.Distance(actual, expected), Is.LessThan(NEAR), $"{actual} and not {expected}");
    }
}
