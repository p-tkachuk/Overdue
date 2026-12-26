using System.Linq;
using System.Numerics;
using NUnit.Framework;
using Overdue.Levels;
using Overdue.Models;
using Overdue.Showing;

namespace Overdue.Tests
{
    /// <summary>Beams between two people, those of scripts and those of dialogs.</summary>
    public sealed class SceneBeamTests
    {
        // Red, half seen, for a second, four units to each side.
        private const string LOOK = "1,0,0,.5,1,0,0,1000,4,4";
        private const string PLAIN = LOOK + ",0,0,0,0";
        private static readonly Vector3 AHEAD = Vector3.UnitX * 10f;

        private static EffectStage WithBeam(string words) => new EffectStage().Say("beam=" + words, 0.1f).Play();

        private static Patch[] Seen(EffectStage stage) => stage.Shown.Patches.ToArray();

        /// <summary>The two ends of a straight beam, that of who sends it first.</summary>
        private static void Goes(Patch patch, Vector3 from, Vector3 to)
        {
            SceneStage.AreNear((patch.First.Place + patch.Fourth.Place) / 2f, from, 0.02f);
            SceneStage.AreNear((patch.Second.Place + patch.Third.Place) / 2f, to, 0.02f);
            SceneStage.AreNear(patch.At.Value, (from + to) / 2f, 0.02f);
        }

        [Test]
        public void ABeamGoesFromHimToTheOther()
        {
            var stage = WithBeam("0,2,0," + PLAIN);
            Assert.That(Seen(stage), Is.Empty);
            Patch patch = Seen(stage.Tick()).Single();
            Goes(patch, EffectStage.HERE, EffectStage.THERE);
            Assert.That(Vector3.Distance(patch.First.Place, patch.Fourth.Place), Is.EqualTo(8f).Within(0.01f));
            Assert.That((patch.Color, patch.First.Alpha), Is.EqualTo((new Vector4(1f, 0f, 0f, 1f), 0.5f)));
            Assert.That(patch.Paint.Picture, Is.Null);
            Assert.That((patch.Paint.Blend, patch.Paint.Depth), Is.EqualTo((PatchBlend.Adds, PatchDepth.Before)));
        }

        [Test]
        public void ItsCornersGoRoundIt()
        {
            Patch patch = Seen(WithBeam("0,2,0," + PLAIN).Tick()).Single();
            Vector3 one = patch.First.Place - patch.Fourth.Place, other = patch.Second.Place - patch.Third.Place;
            Assert.That(Vector3.Dot(one, other), Is.GreaterThan(0f));
        }

        [Test]
        public void ItFacesTheEye()
        {
            var stage = WithBeam("0,2,0," + PLAIN).Tick();
            Patch patch = Seen(stage).Single();
            Vector3 side = Vector3.Normalize(patch.First.Place - patch.Fourth.Place);
            Assert.That(Vector3.Dot(side, EffectStage.HERE - SceneStage.ATFIRST.Place), Is.EqualTo(0f).Within(1f));
        }

        [Test]
        public void ItFacesTheEyeThatShakes()
        {
            Vector3 SideWith(string quake)
            {
                var stage = new EffectStage().Say("beam=0,2,0," + PLAIN, 0.1f).SayOfTheScene(quake).Play().Tick(2);
                Patch patch = Seen(stage).Single();
                Vector3 one = patch.First.Place, other = patch.Fourth.Place;
                Vector3 side = Vector3.Normalize(one - other);
                Vector3 toEye = Vector3.Normalize(stage.Shown.Eye.Place - (one + other) / 2f);
                Assert.That(Vector3.Dot(side, toEye), Is.EqualTo(0f).Within(0.002f), quake);
                return side;
            }

            Vector3 still = SideWith("equake=0,0,0,0,0,0,0"), shaken = SideWith("equake=0,0,0,0,200,200,200");
            Assert.That(Vector3.Distance(still, shaken), Is.GreaterThan(0.01f));
        }

        [Test]
        public void ItLastsItsTime()
        {
            var stage = WithBeam("0,2,0,1,0,0,1,0,0,1,1000,4,4,0,0,0,0").Tick(6);
            Assert.That(Seen(stage).Single().Color, Is.EqualTo(new Vector4(0.5f, 0f, 0.5f, 1f)));
            stage.Stage.Frame(0f);
            Assert.That(Seen(stage).Single().Color.X, Is.EqualTo(0.4f).Within(0.001f));
            stage.Stage.Frame(0f);
            Assert.That(Seen(stage).Single().Color.X, Is.EqualTo(0.4f).Within(0.001f));
            Assert.That(Seen(stage.Tick(4)), Has.Length.EqualTo(1));
            Assert.That(Seen(stage.Tick()), Is.Empty);
        }

        [Test]
        public void TheShortestIsSeenOnce()
        {
            var stage = WithBeam("0,2,0,1,0,0,1,1,0,0,20,4,4,0,0,0,0").Tick();
            Assert.That(Seen(stage), Has.Length.EqualTo(1));
            Assert.That(Seen(stage.Tick()), Is.Empty);
        }

        [Test]
        public void ItLastsLongerThanItsScript()
        {
            var stage = WithBeam("0,2,0," + PLAIN).Tick();
            stage.Scene.Stop();
            Assert.That(Seen(stage.Tick(5)), Has.Length.EqualTo(1));
        }

        [Test]
        public void ItBeginsAndEndsAtSpotsOfTheirModels()
        {
            var stage = new EffectStage().Say("beam=HAND,2,#1," + PLAIN, 0.1f);
            stage.GiveModel(stage.Clerk, "clerk.md2").With("hand", AHEAD, AHEAD + Vector3.UnitZ * 3f, AHEAD * 4f);
            stage.Clerk.Look.Model = "clerk.md2!red";
            stage.GiveModel(stage.Guard, "guard.md2").With("a", AHEAD, AHEAD, AHEAD).With("b", -AHEAD, -AHEAD, -AHEAD);
            stage.Play();
            stage.Clerk.Look.Moment = new Moment(3, 4, 0.5f);
            stage.Clerk.Look.Scale = new Vector3(2f, 1f, 1f);
            stage.Clerk.Look.Offset = new Vector3(0f, 0f, 100f);
            stage.Tick();
            Goes(Seen(stage).Single(), EffectStage.HERE + new Vector3(40f, 0f, 104.5f), EffectStage.THERE - AHEAD);
        }

        [Test]
        public void ItGoesToWhereTheyAreDrawn()
        {
            var stage = new EffectStage().Say("beam=0,2,hand," + PLAIN, 0.1f);
            stage.GiveModel(stage.Guard, "guard.md2").With("hand", AHEAD, AHEAD, AHEAD);
            stage.Play().Tick();
            stage.Clerk.MoveTo(EffectStage.HERE + Vector3.UnitY * 40f, Vector3.Zero);
            stage.Guard.MoveTo(EffectStage.THERE, new Vector3(0f, 180f, 0f));
            stage.Stage.Frame(0.05f);
            Goes(Seen(stage).Single(), EffectStage.HERE + Vector3.UnitY * 20f, EffectStage.THERE + Vector3.UnitY * 10f);
        }

        [Test]
        public void WithoutTheSpotItIsHisPlace()
        {
            var stage = new EffectStage().Say("beam=hand,2,hand," + PLAIN, 0.1f);
            stage.GiveModel(stage.Clerk, "clerk.md2").With("foot", AHEAD, AHEAD, AHEAD);
            stage.Guard.Look.Model = null;
            stage.Clerk.Look.Offset = Vector3.UnitZ * 30f;
            Goes(Seen(stage.Play().Tick()).Single(), EffectStage.HERE, EffectStage.THERE);
        }

        [Test]
        public void ItHasThePictureOfItsNumber()
        {
            var stage = WithBeam("0,2,0," + LOOK + ",2,0,0,0").Tick();
            PatchPaint paint = Seen(stage).Single().Paint;
            Assert.That(paint.Picture, Is.Not.Null.And.SameAs(stage.Kit.Pictures.Get("bolt")));
            Assert.That(paint.IsRepeated, Is.True);
            Assert.That(Seen(stage.Tick()).Single().Paint, Is.SameAs(paint));
            Assert.That(Seen(stage).Single().Second.Part.X, Is.Not.EqualTo(Seen(stage).Single().First.Part.X));
        }

        [TestCase("0")]
        [TestCase("3")]
        [TestCase("99")]
        public void ItHasNoPicture(string number)
        {
            var stage = WithBeam($"0,2,0,{LOOK},{number},0,0,0").Tick();
            Assert.That(Seen(stage).Single().Paint.Picture, Is.Null);
        }

        [Test]
        public void ItsGlowHasNoPicture()
        {
            Patch[] both = Seen(WithBeam("0,2,0," + LOOK + ",2,0,0,32").Tick());
            Assert.That(both.Select(one => one.Paint.Picture != null), Is.EqualTo(new[] { true, false }));
        }

        [TestCase("0,3,0,")]
        [TestCase("0,9,0,")]
        [TestCase("0,guard,0,")]
        public void ThereIsNobodyToGoTo(string ends)
        {
            var stage = WithBeam(ends + PLAIN).Tick();
            Assert.That(Seen(stage), Is.Empty);
        }

        [TestCase(true)]
        [TestCase(false)]
        public void ItEndsWhenOneOfThemLeaves(bool isHe)
        {
            var stage = WithBeam("0,2,0," + PLAIN).Tick();
            stage.Stage.Level.Remove(isHe ? stage.Clerk : stage.Guard);
            Assert.That(Seen(stage.Tick()), Is.Empty);
        }

        [Test]
        public void ADialogMakesAndEndsBeams()
        {
            var stage = new EffectStage().Say("beam=0,2,0," + PLAIN, 0.1f).Play();
            stage.GiveModel(stage.Guard, "guard.md2").With("hand", AHEAD, AHEAD, AHEAD);
            stage.Stage.Dialogs.Say(
                $"BEAM_CreateBeamEx {stage.Guard.Number} hand {stage.Clerk.Number} 0 {PLAIN.Replace(',', ' ')}");
            stage.Stage.Frame(0f);
            Goes(Seen(stage).Single(), EffectStage.THERE + AHEAD, EffectStage.HERE);
            Assert.That(Seen(stage.Tick()), Has.Length.EqualTo(2));
            stage.Stage.Dialogs.Say("BEAM_KillBeam " + stage.Clerk.Number);
            Goes(Seen(stage.Tick()).Single(), EffectStage.THERE + AHEAD, EffectStage.HERE);
            stage.Stage.Dialogs.Say("BEAM_KillBeam " + stage.Guard.Number);
            Assert.That(Seen(stage.Tick()), Is.Empty);
        }

        [Test]
        public void ADialogsBeamThatIsWrongIsNone()
        {
            var stage = new EffectStage().Play();
            stage.Stage.Dialogs.Say("BEAM_CreateBeamEx 7777 0 1 0 " + PLAIN.Replace(',', ' '));
            stage.Stage.Dialogs.Say($"BEAM_CreateBeamEx {stage.Guard.Number} 0 {stage.Clerk.Number} 0 1 0 0");
            stage.Stage.Dialogs.Say("BEAM_KillBeam 7777");
            Assert.That(Seen(stage.Tick()), Is.Empty);
        }

        [Test]
        public void ANewLevelHasNoBeams()
        {
            var stage = WithBeam("0,2,0,1,0,0,1,1,0,0,9000,4,4,0,0,0,0").Tick();
            stage.Stage.Change();
            Assert.That(Seen(stage.Tick()), Is.Empty);
        }

        [Test]
        public void WhatOthersShowStays()
        {
            var stage = WithBeam("0,2,0," + PLAIN).Tick();
            stage.Shown.Patches.Clear();
            stage.Shown.Patches.Add(default);
            stage.Stage.Scenes.Show(stage.Shown);
            Assert.That(stage.Shown.Patches, Has.Count.EqualTo(2));
        }
    }
}
