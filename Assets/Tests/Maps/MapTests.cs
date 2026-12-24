using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Numerics;
using NUnit.Framework;
using Overdue.Maps;

namespace Overdue.Tests
{
    /// <summary>Reading a map, what is in it, and which of its faces are drawn.</summary>
    public sealed class MapTests
    {
        private const uint SKY = 0x4;
        private const uint NOT_DRAWN = 0x80;
        private const uint FOG = 0x40000000;

        [Test]
        public void TheNamesAreThoseOfTheFilesInTheFolder()
        {
            var level = new MadeUpLevel();
            level.Files.All["maps/tubs.bsp"] = new byte[0];
            level.Files.All["maps/harbour.bsp"] = new byte[0];
            level.Files.All["maps/harbour.txt"] = new byte[0];
            level.Files.All["maps/old/attic.bsp"] = new byte[0];

            Assert.That(level.Maps.Names, Is.EqualTo(new[] { "harbour", "tubs" }));
        }

        [Test]
        public void AMapThatIsNotThereIsNull() => Assert.That(new MadeUpLevel().Maps.Read("nowhere"), Is.Null);

        [Test]
        public void AMapIsReadInAnyCaseOfItsNameAndIsNewEachTime()
        {
            var level = new MadeUpLevel();
            level.Files.All["maps/tubs.bsp"] = new MadeUpMap().ToFile();
            IMaps maps = level.Maps;

            Assert.That(maps.Read("TUBS"), Is.Not.Null);
            Assert.That(maps.Read("tubs").Name, Is.EqualTo("tubs"));
            Assert.That(maps.Read("tubs"), Is.Not.SameAs(maps.Read("tubs")));
        }

        [Test]
        public void ThingsHaveTheirWords()
        {
            const string THINGS = "{\n\"classname\" \"worldspawn\"\n\"Sky\" \"dusk\"\n}\n"
                + "{\n\"classname\" \"func_door\"\n\"model\" \"*1\"\n\"wait\" \"3\"\n\"wait\" \"-1\"\n}\n";
            IMap map = new MadeUpLevel().Read(new MadeUpMap { Things = THINGS });

            Assert.That(map.Things.Count, Is.EqualTo(2));
            Assert.That(map.Things[0]["sky"], Is.EqualTo("dusk"));
            Assert.That(map.Things[1]["Model"], Is.EqualTo("*1"));
            Assert.That(map.Things[1]["wait"], Is.EqualTo("-1"));
            Assert.That(map.ThingsText, Is.EqualTo(THINGS));
        }

        [Test]
        public void BodiesHaveTheBoxesOfTheFile()
        {
            var made = new MadeUpMap();
            made.Boxes[0] = (new Vector3(-512, -256, 0), new Vector3(512, 256, 128));
            made.Boxes[2] = (new Vector3(8, 16, 24), new Vector3(32, 40, 48));
            IMap map = new MadeUpLevel().Read(made);

            Assert.That(map.Bodies.Count, Is.EqualTo(3));
            Assert.That(map.Bodies[0].Lowest, Is.EqualTo(new Vector3(-512, -256, 0)));
            Assert.That(map.Bodies[2].Lowest, Is.EqualTo(new Vector3(8, 16, 24)));
            Assert.That(map.Bodies[2].Highest, Is.EqualTo(new Vector3(32, 40, 48)));
        }

        [Test]
        public void FacesHaveTheNumbersAndBodiesOfTheFile()
        {
            var made = new MadeUpMap();
            int plain = made.AddFinish("plain");
            int hidden = made.AddFinish("plain", NOT_DRAWN);
            made.AddFace(plain, MadeUpMap.Floor(0, 0, 64, 64));
            made.AddFace(hidden, MadeUpMap.Floor(64, 0, 128, 64));
            made.AddFace(plain, MadeUpMap.Floor(128, 0, 192, 64));
            made.AddFace(plain, MadeUpMap.Floor(0, 0, 64, 64, 8), body: 1);
            IMap map = new MadeUpLevel().Read(made);

            Assert.That(map.Faces.Select(face => face.Number), Is.EqualTo(new[] { 0, 2, 3 }));
            Assert.That(map.Faces.Select(face => face.Body), Is.EqualTo(new[] { 0, 0, 1 }));
        }

        [TestCase(0u, 0, true)]
        [TestCase(0u, 1, true)]
        [TestCase(NOT_DRAWN, 0, false)]
        [TestCase(NOT_DRAWN, 1, false)]
        [TestCase(SKY, 0, false)]
        [TestCase(SKY, 1, true)]
        [TestCase(SKY | NOT_DRAWN, 0, false)]
        [TestCase(SKY | NOT_DRAWN, 1, true)]
        [TestCase(FOG, 0, true)]
        [TestCase(FOG, 1, false)]
        [TestCase(FOG | NOT_DRAWN, 0, false)]
        public void WhetherAFaceIsDrawnGoesByItsFlagsAndItsBody(uint flags, int body, bool isDrawn)
        {
            var made = new MadeUpMap();
            made.AddFace(made.AddFinish("plain", flags), MadeUpMap.Floor(0, 0, 64, 64), body: body);

            Assert.That(new MadeUpLevel().Read(made).Faces.Count, Is.EqualTo(isDrawn ? 1 : 0));
        }

        [TestCase(true, 0, false)]
        [TestCase(true, 1, true)]
        public void AFaceWhosePictureCannotBeSeenIsNotDrawn(bool hasAlpha, byte alpha, bool isDrawn)
        {
            var level = new MadeUpLevel();
            level.Pictures.Add("textures/clear", hasAlpha, alpha);
            var made = new MadeUpMap();
            made.AddFace(made.AddFinish("clear"), MadeUpMap.Floor(0, 0, 64, 64));

            Assert.That(level.Read(made).Faces.Count, Is.EqualTo(isDrawn ? 1 : 0));
        }

        [Test]
        public void AFileThatIsNoMapCannotBeRead()
        {
            byte[] whole = SomeMap().ToFile();
            byte[] newer = (byte[])whole.Clone();
            newer[4] = 39;

            Assert.That(() => Read(new byte[0]), Throws.InstanceOf<InvalidDataException>());
            Assert.That(() => Read(new byte[4000]), Throws.InstanceOf<InvalidDataException>());
            Assert.That(() => Read(newer), Throws.InstanceOf<InvalidDataException>());
            Assert.That(() => Read(whole.Take(whole.Length - 100).ToArray()), Throws.InstanceOf<InvalidDataException>());
        }

        [Test]
        public void ADamagedMapIsReadOrRefusedAndNothingElse()
        {
            byte[] whole = SomeMap().ToFile();
            var random = new Random(5);
            for (int round = 0; round < 3000; round++)
            {
                byte[] damaged = (byte[])whole.Clone();
                for (int change = 0; change <= round % 4; change++)
                {
                    damaged[random.Next(damaged.Length)] = (byte)random.Next(256);
                }

                try
                {
                    IMap map = Read(damaged);
                    ILightmaps light = map.Light();
                    var lights = new Lights { Step = 1 };
                    lights.Glows.Add(new Glow(new Vector3(8, 8, 8), 200, Vector3.One));
                    foreach (Face face in light.Update(lights))
                    {
                        light.Paint(face, new byte[face.LightWidth * face.LightHeight * 3]);
                    }

                    map.LightAt(new Vector3(8, 8, 8), lights);
                }
                catch (InvalidDataException)
                {
                }
            }
        }

        [Test]
        public void SeveralThreadsMayAskAtOnce()
        {
            var level = new MadeUpLevel();
            level.Files.All["maps/room.bsp"] = SomeMap().ToFile();
            IMaps maps = level.Maps;
            IMap map = maps.Read("room");
            var lights = new Lights();

            Vector3[] found = ParallelEnumerable.Range(0, 200)
                .Select(index => (index % 2 == 0 ? map : maps.Read("room")).LightAt(new Vector3(8, 8, 8), lights))
                .ToArray();

            Assert.That(new HashSet<Vector3>(found).Count, Is.EqualTo(1));
        }

        private static IMap Read(byte[] file)
        {
            var level = new MadeUpLevel();
            level.Files.All["maps/room.bsp"] = file;
            return level.Maps.Read("room");
        }

        private static MadeUpMap SomeMap()
        {
            var map = new MadeUpMap { Light = Enumerable.Range(0, 400).Select(value => (byte)value).ToArray() };
            int plain = map.AddFinish("plain");
            int water = map.AddFinish("plain-water", 0x8);
            int turns = map.AddFinish("+0plain", next: 1);
            map.AddFace(plain, MadeUpMap.Floor(0, 0, 64, 64), new byte[] { 0, 1 }, 0);
            map.AddFace(turns, MadeUpMap.Floor(64, 0, 128, 64), new byte[] { 0 }, 150);
            map.AddFace(water, MadeUpMap.Floor(0, 0, 200, 64, -16));
            map.AddFace(plain, MadeUpMap.Ceiling(0, 0, 64, 64, -32), body: 1);
            return map;
        }
    }
}
