using System.Linq;
using Overdue.Levels;
using Overdue.Models;
using Vector2 = System.Numerics.Vector2;
using Vector3 = System.Numerics.Vector3;

namespace Overdue.Tests
{
    /// <summary>Made-up levels with many things.</summary>
    internal static class CrowdedLevels
    {
        public static Skin OneOf(string picture) => new Skin(new[] { new Pass(picture) }, false);

        public static MadeUpModel Moving()
        {
            var model = new MadeUpModel(Vector3.Zero, new Vector3(0, 10, 0)) { HasFace = true };
            return model.Add(OneOf("red")).Add(new Skin(
                new[] { new Pass("green", Blend.Mixes, drift: new Vector2(0.1f, 0)) }, true), aside: 5);
        }

        /// <summary>Things of all kinds, some of them with models that they share, a square and a cube.</summary>
        public static DrawnLevel Crowded()
        {
            var crowded = new DrawnLevel();
            crowded.Paint("red", 200, 0, 0);
            crowded.Paint("green", 0, 200, 0);
            var twice = new MadeUpModel().Add(new Skin(
                new[] { new Pass("red", Blend.Mixes) }, false,
                new Skin(new[] { new Pass("red", Blend.Mixes, takesThingsAlpha: true) }, true)));
            MadeUpModel[] models =
            {
                Moving(), MadeUpModel.Showing("red"), twice,
                MadeUpModel.With(new Pass("green", layout: Layout.Ball)),
            };
            for (int number = 0; number < 40; number++)
            {
                Entity thing = crowded.AddThing(
                    models[number % models.Length], new Vector3(100 + number % 7, number * 4 - 80, number % 5 * 10));
                if (number % 10 == 9)
                {
                    thing.Look.Blend = Blend.Adds;
                }
            }

            crowded.AddThing(models[0], new Vector3(50, 0, 0)).Look.Model = Look.SQUARE;
            crowded.AddThing(models[0], new Vector3(50, 20, 0)).Look.Model = Look.HYPERCUBE;
            return crowded;
        }

        /// <summary>
        /// As much as the largest maps have: 480 things of 76 models, 32,640 places and 960 passes, all in the view.
        /// </summary>
        public static DrawnLevel Full()
        {
            var full = new DrawnLevel();
            full.Paint("red", 200, 0, 0);
            full.Paint("green", 0, 200, 0);
            MadeUpModel[] models = Enumerable.Range(0, 76)
                .Select(number => new MadeUpModel(Vector3.Zero, new Vector3(0, 10, 0)) { HasFace = number % 4 == 0 }
                    .Add(OneOf("red"), times: 9)
                    .Add(OneOf("green"), aside: 5, times: 8))
                .ToArray();
            for (int number = 0; number < 480; number++)
            {
                full.AddThing(
                    models[number % models.Length], new Vector3(200 + number / 24 * 10, number % 24 * 10 - 120, 0));
            }

            return full;
        }
    }
}
