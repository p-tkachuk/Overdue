using System.Linq;
using System.Numerics;
using NUnit.Framework;
using Overdue.Levels;

namespace Overdue.Tests
{
    /// <summary>What somebody plays, and the lines about the level.</summary>
    public sealed class OrderPlayTests
    {
        private OrderStage stage;
        private Entity guard;

        [SetUp]
        public void Begin()
        {
            stage = new OrderStage();
            guard = stage.Add("guard", Vector3.Zero, "sequence", "4:1");
        }

        [TestCase("ANIM_PlayAnim guard talk_b", "talk_b", ActKind.Once, false)]
        [TestCase("ANIM_PlayAnim guard talk_b 0 1 0", "talk_b", ActKind.Once, true)]
        [TestCase("ANIM_PlayAnim guard talk_b 1 0 0", "talk_b", ActKind.Loop, false)]
        [TestCase("ANIM_PlayAnim guard talk_b 0 1 1", "talk_b", ActKind.Hold, true)]
        [TestCase("ANIM_PlaySequence guard sit_c 1 1 0", "sit_", ActKind.Once, false)]
        [TestCase("ANIM_ShowFrame guard 71", null, ActKind.Frame, true)]
        public void AnAnimationIsAskedOfHim(string line, string sequence, ActKind kind, bool isAtOnce)
        {
            stage.Say(line);

            Act act = guard.Animation.Asked.Single();
            Assert.That((act.Sequence, act.Kind, act.IsAtOnce), Is.EqualTo((sequence, kind, isAtOnce)));
            Assert.That(act.Frame, Is.EqualTo(kind == ActKind.Frame ? 71 : 0));
        }

        [TestCase("ANIM_MakeSmart guard")]
        [TestCase("ANIM_Stop guard")]
        public void AllIsForgotten(string line)
        {
            guard.Animation.Ask(new Act("talk_a", ActKind.Loop));

            stage.Say(line);

            Assert.That(guard.Animation.IsAsked, Is.False);
        }

        [TestCase("rca guard gest_b", 1)]
        [TestCase("rca 4:1 gest_b", 1)]
        [TestCase("rca npc gest_b", 1)]
        [TestCase("rca guard", 0)]
        [TestCase("rca somebody gest_b", 0)]
        public void ALineOfTheConsoleHasSomebodyPlay(string line, int count)
        {
            stage.Tell(line);

            Assert.That(guard.Animation.Asked.Count, Is.EqualTo(count));
            Assert.That(guard.Animation.Asked.All(act =>
                act.Sequence == "gest_b" && act.Kind == ActKind.Once && !act.IsAtOnce), Is.True);
        }

        [TestCase(true)]
        [TestCase(false)]
        public void ANameIsUsedAndACornerCalled(bool isDialog)
        {
            stage.Texts["what$"] = "door";
            foreach (string line in new[] { "target what$", "pathtarget corner" })
            {
                _ = isDialog ? stage.Say(line) : stage.Tell(line);
            }

            Assert.That(stage.Said, Is.EqualTo(new[] { "use door" }));
            Assert.That(stage.Level.CalledCorner, Is.EqualTo("corner"));
        }

        [TestCase("goto 1 2 3", 1f, 2f, 3f)]
        [TestCase("goto 1 2", 10f, 20f, 30f)]
        public void TheLeaderIsPutSomewhereByTheConsole(string line, float x, float y, float z)
        {
            stage.Hero.PutAt(stage.Hero.Place, new Vector3(0f, 45f, 0f));
            stage.Tick();

            stage.Tell(line);

            Assert.That(stage.Hero.PlaceBefore, Is.EqualTo(new Vector3(x, y, z)));
            Assert.That(stage.Hero.Angles.Y, Is.EqualTo(45f));
        }

        [Test]
        public void WhatCannotBeSeenIsKnownAllTheSame()
        {
            stage.Say("ANIM_PlayAnim guard talk_b").Say("ANIM_MakeStupid guard").Say("AI_SnapMove guard")
                .Say("AI_SetXYZ guard 5 5 5");

            Assert.That(guard.PlaceBefore, Is.EqualTo(Vector3.Zero));
            Assert.That(guard.Animation.Asked.Single().Sequence, Is.EqualTo("talk_b"));
            Assert.That(stage.Dialogs.Has("ANIM_MakeStupid") && stage.Dialogs.Has("AI_SnapMove"), Is.True);
        }

        [Test]
        public void ALineWithoutItsWordsHarmsNobody()
        {
            foreach (string command in new[]
            {
                "AI_GrabEntity", "AI_ReleaseEntity", "AI_DestroyEntity", "AI_GetEdictNumber", "AI_FindEntity",
                "FindEntBySeq", "AI_GetClosestEntity", "Ent_GetSpecificClosestToPoint", "AI_SpawnEntity",
                "SpawnEntity2", "AI_SetXYZ", "AI_SetZ", "AI_SetPitch", "AI_SetYaw", "AI_SetRoll", "ENT_InstantXYZ",
                "ENT_InstantYPR", "AI_GetXYZ", "AI_GetYaw", "AI_GetRoll", "AI_GetPlayerLocation", "AI_Distance2d",
                "AI_Distance3d", "AI_DistanceSquared3d", "AI_SetScale", "ScaleEntity", "ShowEntity", "ENT_SetColor",
                "entkey", "AI_WaitAndFace", "AI_Wait", "AI_SeekAndFace", "AI_Seek", "AI_SeekAndTouch", "AI_Path",
                "AI_FollowRigid", "AI_AvoidEnts", "AI_NoEntCollision", "AI_SetCompletionCallback", "ANIM_SetCallback",
                "ANIM_PlayAnim", "ANIM_PlaySequence", "ANIM_ShowFrame", "ANIM_MakeSmart", "ANIM_Stop", "target",
                "pathtarget", "SetPlayerModel", "light_setambientcolor", "light_setambientdir",
            })
            {
                stage.Say(command).Say(command + " guard");
            }

            stage.Tell("rca").Tell("goto");
            Assert.That(stage.Level.Leader, Is.Not.Null);
        }

        [TestCase("ANIM_PlayAnim guard")]
        [TestCase("ANIM_PlayAnim guard \"\" 1 1 0")]
        [TestCase("ANIM_PlaySequence guard")]
        public void WithoutANameNothingIsPlayed(string line)
        {
            stage.Say(line);

            Assert.That(guard.Animation.IsAsked, Is.False);
        }

        [Test]
        public void ALevelWithoutALeaderAndWithoutALampHarmsNobody()
        {
            stage.Level.Leader = null;
            stage.Level.Lamp = null;

            stage.Say("AI_GetPlayerLocation x y z").Say("SetPlayerModel somebody").Say("AI_GrabEntity PlayerChar0 h")
                .Say("light_setambientcolor 1 0.5 0").Say("light_setambientdir 10 20 30").Tell("goto 1 2 3");

            Assert.That(stage.Numbers.ContainsKey("x"), Is.False);
            Assert.That(stage.Numbers["h"], Is.EqualTo(-1));
            Assert.That(stage.Level.Lamp.Color, Is.EqualTo(new Vector3(1f, 0.5f, 0f)));
            Assert.That(stage.Level.Lamp.Direction, Is.EqualTo(new Vector3(20f, 10f, 30f)));
        }
    }
}
