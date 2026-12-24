using System;
using System.Collections.Generic;
using System.Numerics;
using NUnit.Framework;
using Overdue.Models;

namespace Overdue.Tests
{
    /// <summary>The light on somebody.</summary>
    public sealed class LightTests
    {
        // As much as two steps of a byte.
        private const float NEAR = 0.01f;

        private static readonly Vector3 AT_PLACE = new Vector3(0.5f, 0.25f, 0.75f);

        private readonly IModelLights lights = ModelsUnderTest.CreateLights();

        [Test]
        public void TheLampOfAWorldThatSaysNothingIsWhiteAndLow()
        {
            Lamp lamp = lights.LampOf(Words());

            Assert.That(lamp.Color, Is.EqualTo(Vector3.One));
            Near(lamp.Direction, new Vector3(-0.35355f, 0.61237f, -0.70711f));
        }

        [TestCase("angle", "90", 0, 1, 0)]
        [TestCase("angles", "-90 0 0", 0, 0, 1)]
        [TestCase("angles", "-30 180 25", -0.86603f, 0, 0.5f)]
        public void TheLampIsWhereTheAnglesOfTheWorldLook(string key, string value, float x, float y, float z) =>
            Near(lights.LampOf(Words((key, value))).Direction, new Vector3(x, y, z));

        [Test]
        public void TheLampHasTheColourOfTheWorld()
        {
            Assert.That(lights.LampOf(Words(("rgb", ".9 .8 1"))).Color, Is.EqualTo(new Vector3(0.9f, 0.8f, 1f)));
            Assert.That(lights.LampOf(Words(("r", ".4"), ("b", "0"))).Color, Is.EqualTo(new Vector3(0.4f, 1f, 0f)));
        }

        [Test]
        public void AThingIsLitByTheMapItsColourOrANumber()
        {
            Assert.That(lights.LightingOf(Words(), null).Number, Is.EqualTo(Lighting.BY_MAP));
            Assert.That(lights.LightingOf(Words(("lighting", "350")), null).Number, Is.EqualTo(350));
            Lighting colored = lights.LightingOf(Words(("rgb", "1 0.5 0")), null);
            Assert.That(colored.Number, Is.EqualTo(Lighting.BY_COLOR));
            Assert.That(colored.Color, Is.EqualTo(new Vector3(1f, 0.5f, 0f)));
        }

        [Test]
        public void ColoursAndAnglesHaveADecimalPointInEveryLanguage() => MadeUpGame.WithDecimalCommas(() =>
        {
            Lamp lamp = lights.LampOf(Words(("r", ".5"), ("angles", "-22.5 45.0 0")));

            Near(lamp.Color, new Vector3(0.5f, 1f, 1f));
            Near(lamp.Direction, new Vector3(0.65328f, 0.65328f, 0.38268f));
            Near(lights.LampOf(Words(("rgb", "0.25 .5 1.0"))).Color, new Vector3(0.25f, 0.5f, 1f));
            Near(lights.LampOf(Words(("angle", "22.5"))).Direction, new Vector3(0.92388f, 0.38268f, 0f));
            Near(lights.LightingOf(Words(("rgb", "0.25 .5 1.0")), null).Color, new Vector3(0.25f, 0.5f, 1f));
        });

        [Test]
        public void ALightingKeepsItsLamp()
        {
            var lamp = new Lamp(Vector3.One, Vector3.UnitX);

            Assert.That(lights.LightingOf(Words(("rgb", "1 1 1")), lamp).Lamp, Is.SameAs(lamp));
            Assert.That(lights.LightingOf(Words(), null).Lamp, Is.Null);
        }

        [TestCase(0, 0.5f, 0.25f, 0.75f)]
        [TestCase(-1, 1f, 0.5f, 0f)]
        [TestCase(350, 0.35f, 0.35f, 0.35f)]
        [TestCase(2500, 1f, 1f, 1f)]
        public void TheNumberSaysWhatLightsFromAllSides(int number, float red, float green, float blue)
        {
            var color = new Vector3(3f, 0.5f, -1f);
            ModelLight light = lights.On(AT_PLACE, Stand(Vector3.Zero), new Lighting(number, color, null));

            Near(light.AllAround, new Vector3(red, green, blue));
            Assert.That(light.HasLamp, Is.False);
        }

        [Test]
        public void TheLampIsTurnedIntoTheModelsOwnSpace()
        {
            // It looks along Y, so what is on the map's X side is on its right.
            var lighting = new Lighting(0, Vector3.Zero, new Lamp(new Vector3(2f, 0.5f, 0f), new Vector3(3, 0, 0)));
            ModelLight light = lights.On(AT_PLACE, Stand(new Vector3(0, 90, 0)), lighting);

            Assert.That(light.HasLamp, Is.True);
            Near(light.Lamp, new Vector3(1f, 0.5f, 0f));
            Near(light.ToLamp, new Vector3(0, -1, 0));
        }

        [Test]
        public void AnOffsetBendsTheLightAndTheScaleDoesNot()
        {
            var lighting = new Lighting(0, Vector3.Zero, new Lamp(Vector3.One, Vector3.UnitX));
            var stance = new Stance(
                new Vector3(50, 60, 70), Vector3.Zero, new Vector3(1, 1, 9), new Vector3(1, 0, 40));

            Near(lights.On(AT_PLACE, stance, lighting).ToLamp, new Vector3(0, 0, -1));
        }

        // Pitch, yaw and roll; the way to a lamp that is up in the map, in the model's own space.
        [TestCase(90, 0, 0, -1, 0, 0)]
        [TestCase(0, 0, 90, 0, -1, 0)]
        [TestCase(30, 70, 0, -0.5f, 0, 0.86603f)]
        [TestCase(90, 40, 90, -1, 0, 0)]
        public void TheLampIsTurnedByPitchAndRollToo(float pitch, float yaw, float roll, float x, float y, float z)
        {
            var lighting = new Lighting(0, Vector3.Zero, new Lamp(Vector3.One, Vector3.UnitZ));

            Near(lights.On(AT_PLACE, Stand(new Vector3(pitch, yaw, roll)), lighting).ToLamp, new Vector3(x, y, z));
        }

        [Test]
        public void AnOffsetIsAlongTheMapsAxesAlsoForSomebodyWhoIsTurned()
        {
            var lighting = new Lighting(0, Vector3.Zero, new Lamp(Vector3.One, Vector3.UnitX));
            var stance = new Stance(
                new Vector3(50, 60, 70), new Vector3(0, 90, 0), Vector3.One, new Vector3(1, 40, 0));

            // From where the model is, the lamp is 40 back along Y, and it looks along Y.
            Near(lights.On(AT_PLACE, stance, lighting).ToLamp, new Vector3(-1, 0, 0));
        }

        [Test]
        public void ALampThatIsNowhereShinesNot()
        {
            var lighting = new Lighting(0, Vector3.Zero, new Lamp(Vector3.One, Vector3.UnitX));
            var stance = new Stance(Vector3.Zero, Vector3.Zero, Vector3.One, Vector3.UnitX);

            Assert.That(lights.On(AT_PLACE, stance, lighting).HasLamp, Is.False);
        }

        // Towards the lamp, half aside, and away from it.
        [TestCase(PassLight.Whole, 0.75f, 0.5f, 0.25f)]
        [TestCase(PassLight.WithoutLamp, 0.25f, 0.25f, 0.25f)]
        [TestCase(PassLight.LampAlone, 0.5f, 0.25f, 0f)]
        [TestCase(PassLight.None, 1f, 1f, 1f)]
        public void ALampShinesOnWhatLooksAtIt(PassLight part, float towards, float aside, float away)
        {
            Vector3[] colors = Shade(new ModelLight(new Vector3(0.25f), new Vector3(0.5f), Vector3.UnitZ), part);

            Near(colors[0], new Vector3(towards));
            Near(colors[1], new Vector3(aside));
            Near(colors[2], new Vector3(away));
        }

        [TestCase(PassLight.Whole)]
        [TestCase(PassLight.WithoutLamp)]
        [TestCase(PassLight.LampAlone)]
        public void WithoutALampAllHasTheSameLight(PassLight part)
        {
            foreach (Vector3 color in Shade(new ModelLight(AT_PLACE), part))
            {
                Near(color, AT_PLACE);
            }
        }

        [Test]
        public void NothingIsBrighterThanOne() => Near(
            Shade(new ModelLight(new Vector3(0.75f), new Vector3(1f, 0f, 0.5f), Vector3.UnitZ), PassLight.Whole)[0],
            new Vector3(1f, 0.75f, 1f));

        [Test]
        public void LightMakesNoGarbage()
        {
            var normals = new Vector3[100];
            var colors = new Vector3[100];
            var lighting = new Lighting(0, Vector3.Zero, new Lamp(Vector3.One, Vector3.UnitX));
            Stance stance = Stand(new Vector3(0, 30, 0));
            void Round()
            {
                ModelLight light = lights.On(AT_PLACE, stance, lighting);
                lights.Shade(light, PassLight.Whole, normals, colors);
            }

            Round();
            long before = GC.GetAllocatedBytesForCurrentThread();
            for (int round = 0; round < 1000; round++)
            {
                Round();
            }

            Assert.That(GC.GetAllocatedBytesForCurrentThread() - before, Is.LessThan(1000));
        }

        private Vector3[] Shade(ModelLight light, PassLight part)
        {
            var normals = new[] { Vector3.UnitZ, new Vector3(0.8660254f, 0f, 0.5f), -Vector3.UnitZ };
            var colors = new Vector3[normals.Length];
            lights.Shade(light, part, normals, colors);
            return colors;
        }

        private static Stance Stand(Vector3 angles) => new Stance(new Vector3(10, 20, 30), angles, Vector3.One);

        private static Dictionary<string, string> Words(params (string Key, string Value)[] words)
        {
            var all = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            foreach ((string key, string value) in words)
            {
                all[key] = value;
            }

            return all;
        }

        private static bool IsNear(Vector3 one, Vector3 other) => Vector3.Distance(one, other) < NEAR;

        private static void Near(Vector3 actual, Vector3 expected) =>
            Assert.That(IsNear(actual, expected), $"{actual} and not {expected}");
    }
}
