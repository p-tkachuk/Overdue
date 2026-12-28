using System.Numerics;
using NUnit.Framework;
using Overdue.Holding;
using Overdue.Pictures;
using Overdue.Showing;
using Overdue.Stories;

namespace Overdue.Tests
{
    /// <summary>Sections 4 and 7: how a photograph is taken and deleted, and what dialogs learn of it.</summary>
    public class PhotographTakenTests
    {
        private static readonly Vector3 SMALL = new Vector3(5f);

        private CameraStage stage;

        [SetUp]
        public void SetUp()
        {
            stage = new CameraStage();
            stage.Tell("photo_on");
        }

        [TearDown]
        public void TearDown() => stage.Dispose();

        [Test]
        public void ForThreeFramesTheCameraIsNotSeen()
        {
            stage.Tell("+photo_zoom_in; photo_snapshot");
            for (int frame = 0; frame < 3; frame++)
            {
                Assert.That(stage.Machine.Asked, Is.Empty);
                stage.Frame();
                Assert.That((stage.IsSeen, stage.Lens.Angle), Is.EqualTo((false, 90f)));
            }

            Assert.That(stage.Machine.Asked, Is.EqualTo(new[] { (256, 256) }));
            stage.Frame();
            Assert.That(stage.Place, Is.EqualTo("1 filled"));
            Assert.That(stage.Photographs[0].Picture, Is.SameAs(stage.View));
            Assert.That(stage.Lens.Angle, Is.LessThan(90f));
        }

        [Test]
        public void TheLineBeginsItAnew()
        {
            stage.Tell("photo_snapshot");
            stage.Frames(2);
            stage.Tell("photo_snapshot");
            stage.Frames(2);
            Assert.That((stage.IsSeen, stage.Machine.Asked.Count), Is.EqualTo((false, 0)));

            stage.Frames(2);
            Assert.That((stage.IsSeen, stage.Machine.Asked.Count), Is.EqualTo((true, 1)));
        }

        [Test]
        public void AFilledPlaceKeepsItsPhotograph()
        {
            Photograph old = CameraStage.Photo();
            stage.Photographs[0] = old;
            stage.Snap();
            Assert.That(stage.Photographs[0], Is.SameAs(old));

            stage.Tell("photo_delete");
            stage.Snap();
            Assert.That(stage.Photographs[0].Picture, Is.SameAs(stage.View));
        }

        [Test]
        public void OnlyThePlaceShownIsEmptied()
        {
            Photograph other = stage.Photographs[1] = CameraStage.Photo();
            stage.Photographs[0] = CameraStage.Photo();
            stage.Tell("photo_gotoslot 0; photo_delete; photo_delete");
            Assert.That((stage.Photographs[0], stage.Photographs[1]), Is.EqualTo(((Photograph)null, other)));
        }

        [Test]
        public void WhatHappensMeanwhileCounts()
        {
            stage.Add("ship", new Vector3(100f, 0f, 0f), SMALL);
            stage.Add("tower", new Vector3(-100f, 0f, 0f), SMALL);
            stage.Tell("photo_snapshot");
            stage.Frames(2);
            stage.Tell("photo_right");
            stage.Holds.Take(Holder.Scene, Things.View);
            stage.Views[Holder.Scene] = new Eye(Vector3.Zero, new Vector3(0f, 180f, 0f), 90f);
            stage.Frame();

            Assert.That(stage.Photographs[0], Is.Null);
            Assert.That(stage.Photographs[1].Seen, Has.Count.EqualTo(1));
            Assert.That(stage.Photographs[1].Seen[0].ClassName, Is.EqualTo("tower"));
        }

        [TestCase("none")]
        [TestCase("away")]
        [TestCase("left")]
        [TestCase("next")]
        public void WithoutAPictureThereIsNoPhotograph(string why)
        {
            Picture view = stage.View;
            stage.Tell("photo_snapshot");
            stage.Frames(2);
            switch (why)
            {
                case "none":
                    stage.View = null;
                    break;
                case "away":
                    stage.Tell("photo_off");
                    break;
                default:
                    stage.Leave();
                    if (why == "next")
                    {
                        stage.Enter();
                    }

                    break;
            }

            stage.Frames(2);
            stage.View = view;
            stage.Tell("photo_on");
            stage.Frames(3);
            Assert.That((stage.Photographs[0], stage.IsSeen), Is.EqualTo(((Photograph)null, why != "left")));
        }

        [TestCase("photo_findentity v sequence 3:1234", 2)]
        [TestCase("Photo_FindEntity v s 3:1234", 2)]
        [TestCase("photo_findentity v targetname GATE", 5)]
        [TestCase("photo_findentity v classname guard", 2)]
        [TestCase("photo_findentity v targetname guard", 0)]
        [TestCase("photo_findentity v message guard", 0)]
        [TestCase("photo_findentity v sequence 8", 0)]
        [TestCase("photo_findentity v sequence", 9)]
        public void ADialogFindsTheFirstPhotographOfSomebody(string line, double answer)
        {
            var nobody = new Photographed(null, null, null);
            stage.Photographs[1] = CameraStage.Photo(nobody, new Photographed("guard", null, "3:1234"));
            stage.Photographs[4] = CameraStage.Photo(new Photographed("guard", "gate", "3:1234"));
            Assert.That(stage.Ask(line), Is.EqualTo(answer));

            stage.Tell("photo_off");
            Assert.That(stage.Ask(line), Is.EqualTo(answer));
        }

        [Test]
        public void WithoutALevelTheLineDoesNothing()
        {
            stage.Leave();
            Assert.That(stage.Ask("photo_findentity v s 3:1234"), Is.EqualTo(9));
        }
    }
}
