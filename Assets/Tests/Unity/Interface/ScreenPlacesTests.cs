using NUnit.Framework;
using Overdue.Unity.Interface;
using MapVector2 = System.Numerics.Vector2;
using Vector2 = UnityEngine.Vector2;

namespace Overdue.Tests
{
    /// <summary>Places of the window on the game's screen: spec.md, 1.</summary>
    public sealed class ScreenPlacesTests
    {
        [TestCase(0, 480, 640, 480, 0, 0)]
        [TestCase(640, 0, 640, 480, 640, 480)]
        [TestCase(200, 1080, 1280, 1080, 100, -30)]
        [TestCase(240, 1080, 1920, 1080, 0, 0)]
        [TestCase(960, 540, 1920, 1080, 320, 240)]
        [TestCase(0, 0, 1920, 1080, -106.6667f, 480)]
        [TestCase(300, 200, 600, 900, 320, 506.6667f)]
        [TestCase(1, 480, 643, 480, 0, 0)]
        [TestCase(0, 487, 640, 487, 0, -3)]
        [TestCase(11, 0, 1303, 960, 0, 480)]
        public void APlaceOfTheWindowIsOneOfTheScreen(
            float right, float up, float width, float height, float across, float down)
        {
            MapVector2 place = ScreenPlaces.ToGame(new Vector2(right, up), width, height);
            Assert.That(place.X, Is.EqualTo(across).Within(0.01f));
            Assert.That(place.Y, Is.EqualTo(down).Within(0.01f));
            Vector2 back = ScreenPlaces.FromGame(new MapVector2(across, down), width, height);
            Assert.That(back.x, Is.EqualTo(right).Within(0.01f));
            Assert.That(back.y, Is.EqualTo(up).Within(0.01f));
        }
    }
}
