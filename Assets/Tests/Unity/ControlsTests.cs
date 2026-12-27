using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using Overdue.App;
using Overdue.Files;
using Overdue.Play;
using UnityEngine;

namespace Overdue.Tests
{
    /// <summary>The keyboard and the mouse in the game's terms.</summary>
    public sealed class ControlsTests
    {
        [Test]
        public void TheGameKnowsEveryKeyByItsName()
        {
            string nowhere = Path.Combine(Path.GetTempPath(), "overdue-controls-tests");
            using var parts = new Parts(new NoFiles(), new GameTexts("nowhere", string.Empty), nowhere, _ => { });
            Assert.That(KeyPlaces.ALL.Select(key => key.Name), Is.Unique);
            Assert.That(KeyPlaces.ALL.SelectMany(key => key.Places), Is.Unique);
            foreach (string name in KeyPlaces.ALL.Select(key => key.Name))
            {
                parts.Keys.Bind(name, "+forward");
                parts.Keys.Press(name);
                parts.Console.Run();
                Assert.That(parts.Keys.Button("forward").IsHeld, name);
                parts.Keys.Release(name);
                parts.Console.Run();
                Assert.That(parts.Keys.Button("forward").IsHeld, Is.False, name);
            }
        }

        [TestCase(960f, 540f, 320f, 240f)]
        [TestCase(960f, 1080f, 320f, 0f)]
        [TestCase(240f, 0f, 0f, 480f)]
        [TestCase(0f, 540f, -106.667f, 240f)]
        public void ThePointerIsOnTheGamesScreenInTheMiddleOfTheWindow(float x, float y, float across, float down)
        {
            System.Numerics.Vector2 place = Controls.ToScreen(new Vector2(x, y), 1920f, 1080f);

            Assert.That(place.X, Is.EqualTo(across).Within(0.01f));
            Assert.That(place.Y, Is.EqualTo(down).Within(0.01f));

            Vector2 back = Controls.ToWindow(place, 1920f, 1080f);
            Assert.That(back.x, Is.EqualTo(x).Within(0.01f));
            Assert.That(back.y, Is.EqualTo(y).Within(0.01f));
        }

        private sealed class NoFiles : IGameFiles
        {
            public string Folder => "nowhere";

            public bool TryRead(string path, out byte[] file)
            {
                file = null;
                return false;
            }

            public bool TryFind(string path, out string place)
            {
                place = null;
                return false;
            }

            public IReadOnlyList<string> List(string folder, string ending) => Array.Empty<string>();

            public IReadOnlyList<string> Folders(string folder) => Array.Empty<string>();
        }
    }
}
