using System;
using System.Linq;
using System.Numerics;
using NUnit.Framework;
using Overdue.Levels;
using Overdue.Models;

namespace Overdue.Tests
{
    /// <summary>What a save says of the level as a whole: its time, the keys, the music, the lamps, the leader's view.</summary>
    internal sealed class WrittenLevelTests : WriteTestBase
    {
        private const uint ENGINE = UnpackedSave.ENGINE, GAME = UnpackedSave.GAME, MUSIC = UnpackedSave.MUSIC;
        private const int LAMPS = 1031;

        [Test]
        public void TheTicksAreWrittenAndTheirSeconds()
        {
            UnpackedSave.SavedNumbers time = Written(level => level.Ticks = 7013).Find(GAME, 3);

            Assert.That((time.Whole(0), time.Float(4)), Is.EqualTo((7013, (float)(7013 * 0.1))));
            Assert.That(time.Bytes.Skip(8), Has.All.Zero);
        }

        [Test]
        public void TheClockGoesOnByAHundredForEachTick()
        {
            var map = new SavedMap();
            var save = new WrittenSave(map);
            byte[] before = save.Blocks().First().Skip(12).ToArray();
            int clock = 2 * (4 + save.MapName.Length) + 1068;

            UnpackedSave.SavedNumbers engine = Written(map, save, level => level.Ticks += 12).Find(ENGINE, 0);

            Assert.That(engine.Whole(clock), Is.EqualTo(1200));
            Assert.That(Enumerable.Range(0, before.Length).Where(at => engine.Bytes[at] != before[at]).All(at =>
                at >= clock && at < clock + 4));
        }

        [Test]
        public void TheKeysAreThoseOfTheProgramAndNotOfTheSave()
        {
            Parts.Keys.Lines[(0, 13)] = "talk";
            Parts.Keys.Lines[(3, 255)] = "jump high";
            Parts.Keys.InUse = 2;
            var map = new SavedMap();
            var save = new WrittenSave(map);
            save.Before.Add((ENGINE, 1, Enumerable.Repeat((byte)0, 4 * 256 + 4).ToArray()));

            byte[] keys = Written(map, save, _ => { }).Find(ENGINE, 1).Bytes;

            var wanted = new byte[13].Append((byte)1).Concat(WrittenSave.Text("talk")).Concat(new byte[4 * 256 - 15])
                .Append((byte)1).Concat(WrittenSave.Text("jump high")).Concat(BitConverter.GetBytes(2));
            Assert.That(keys, Is.EqualTo(wanted));
        }

        [TestCase("mp3/mill/night.mp3")]
        [TestCase(null)]
        public void TheMusicIsWhatPlaysNow(string music)
        {
            UnpackedSave.SavedNumbers written = Written(level => level.Music = music).Find(MUSIC, 0);

            Assert.That(written?.Bytes, Is.EqualTo(music == null ? null : WrittenSave.Text(music)));
        }

        [Test]
        public void MusicThatHasBegunSinceGetsABlock()
        {
            var map = new SavedMap();
            var save = new WrittenSave(map) { Music = null };

            Assert.That(Written(map, save, level => level.Music = "a.mp3").Find(MUSIC, 0).Bytes, Is.EqualTo(WrittenSave.Text("a.mp3")));
        }

        [Test]
        public void ALampThatWasSwitchedIsOutOrLit()
        {
            SavedMap map = new SavedMap().With("classname", "light", "style", "40").With("classname", "light", "style", "41")
                .With("classname", "light", "style", "42");
            WrittenSave save = new WrittenSave(map).WithLamp(40, "a").WithLamp(41, "m").WithLamp(42, "mama").With(
                new WrittenEntity(2, "light"), new WrittenEntity(3, "light"), new WrittenEntity(4, "light"));

            UnpackedSave written = Written(map, save, level =>
            {
                level.Lights.Out.Remove(40);
                level.Lights.Out.Add(41);
            });

            Assert.That(new[] { 40, 41, 42 }.Select(lamp => written.Field(LAMPS + lamp)), Is.EqualTo(new[] { "m", "a", "mama" }));
        }

        [Test]
        public void TheLeadersBlockHasHisPlaceAndHisVelocityInEighths()
        {
            UnpackedSave.SavedNumbers block = OfLeader(leader =>
            {
                leader.PutAt(new Vector3(10.3f, -10.3f, 5000f), leader.Angles);
                leader.Velocity = new Vector3(-1.99f, 0.1f, 300f);
            });

            Assert.That(new[] { 142, 144, 146, 148, 150, 152 }.Select(block.Short), Is.EqualTo(new[] { 82, -82, 32767, -15, 0, 2400 }));
        }

        [TestCase(90f, 16384)]
        [TestCase(-90f, 49152)]
        [TestCase(450f, 16384)]
        public void TheLeadersBlockHasHisYawTwice(float yaw, int turns)
        {
            UnpackedSave.SavedNumbers block = OfLeader(leader => leader.PutAt(leader.Place, new Vector3(0f, yaw, 0f)));

            Assert.That(block.Float(92), Is.EqualTo(yaw));
            Assert.That((ushort)block.Short(158), Is.EqualTo(turns).Within(1));
        }

        [Test]
        public void OfTheLeadersBlockOnlyThatIsWrittenThatHasChanged()
        {
            byte[] before = ViewBlock();

            Assert.That(OfLeader(_ => { }).Bytes, Is.EqualTo(before));
            Assert.That(OfLeader(leader => leader.PutAt(Vector3.One, leader.Angles)).Changed(before), Is.EqualTo(new[] { 140, 144 }));
        }

        [Test]
        public void TheWorldsLampIsWrittenWithTheAnglesOfItsDirection()
        {
            // Down by 30 degrees, and to the left.
            UnpackedSave.SavedNumbers world = Written(level => level.Lamp = new Lamp(
                new Vector3(0.5f, 0.25f, 1f), new Vector3(0f, MathF.Sqrt(3f), -1f))).Entity(0);

            Assert.That(world.Three(48), Is.EqualTo(new Vector3(0.5f, 0.25f, 1f)));
            Assert.That(Vector3.Distance(world.Three(136), new Vector3(30f, 90f, 0f)), Is.LessThan(0.01f));
        }

        [Test]
        public void ALampAlongTheAxisGetsAWholeTurnAsNoAnglesSayNothing()
        {
            UnpackedSave.SavedNumbers world = Written(level => level.Lamp = new Lamp(Vector3.One, Vector3.UnitX * 2f)).Entity(0);

            Assert.That(world.Three(136), Is.EqualTo(new Vector3(0f, 360f, 0f)));
        }

        [Test]
        public void AYawOfTheLampIsNeverBelowNothing()
        {
            UnpackedSave.SavedNumbers world = Written(level => level.Lamp = new Lamp(Vector3.One, -Vector3.UnitY)).Entity(0);

            Assert.That(world.Float(140), Is.EqualTo(270f).Within(0.01f));
        }

        [Test]
        public void ALampThatIsBlackIsAlmostBlackAsNoColorSaysNothing()
        {
            UnpackedSave.SavedNumbers world = Written(level => level.Lamp = new Lamp(Vector3.Zero, Vector3.UnitY)).Entity(0);

            Assert.That(world.Three(48), Is.EqualTo(new Vector3(0.0005f)));
        }

        [Test]
        public void ALampThatIsAsGoodAsTheSameChangesNothing()
        {
            var map = new SavedMap("rgb", "1 1 1", "angles", "0 1 0");
            var save = new WrittenSave(map);

            UnpackedSave written = Written(map, save, level =>
                level.Lamp = new Lamp(new Vector3(1.0005f, 1f, 1f), new Vector3(0f, 0.9995f, 0f)));

            Assert.That(written.Entity(0).Bytes, Is.EqualTo(save.World.Bytes));
        }

        [Test]
        public void OfTheWorldNothingElseIsWritten()
        {
            UnpackedSave.SavedNumbers world = Written(level =>
            {
                level.Find(0).PutAt(Vector3.One, Vector3.One);
                level.Find(0).Look.Alpha = 0.5f;
                level.Find(0).Hum = "wind.wav";
            }).Entity(0);

            Assert.That(world.Bytes, Is.EqualTo(Before.World.Bytes));
        }

        [Test]
        public void StreamsOfSparksGoWithWhatTheyComeFrom()
        {
            var map = new SavedMap();
            WrittenSave save = new WrittenSave(map).With(new WrittenEntity(5, "crate"), new WrittenEntity(6, "crate"));
            save.Behind.Add((GAME, 10, new[] { 5, 6, 5, 1 }.SelectMany((number, index) => Row(number, index)).ToArray()));

            UnpackedSave written = Written(map, save, level => level.Remove(level.Find(5)));

            Assert.That(written.Find(GAME, 10).Bytes, Is.EqualTo(Row(6, 1).Concat(Row(1, 3))));
        }

        private static byte[] Row(int number, int filled)
        {
            byte[] row = Enumerable.Repeat((byte)(filled + 1), 132).ToArray();
            BitConverter.GetBytes(number).CopyTo(row, 88);
            return row;
        }

        private static byte[] ViewBlock() => Enumerable.Repeat((byte)9, 724).ToArray();

        private UnpackedSave.SavedNumbers OfLeader(Action<Entity> change)
        {
            var map = new SavedMap();
            var save = new WrittenSave(map);
            save.Between.Add((GAME, 2, ViewBlock()));
            return Written(map, save, level => change(level.Leader)).Find(GAME, 2);
        }
    }
}
