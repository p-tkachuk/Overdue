using System;
using System.Collections.Generic;
using System.Numerics;
using Overdue.Asking;
using Overdue.Dialogs;
using Overdue.Holding;
using Overdue.Leading;
using Overdue.Levels;
using Overdue.Settings;
using Overdue.Showing;

namespace Overdue.Skills
{
    /// <summary>What the party picks up and harvests in one level, and what the commands do there.</summary>
    internal sealed class SkillRun : ISkillsRun
    {
        /// <summary>The command that has somebody pick something up.</summary>
        public const string PICK_UP = "pickup_getitem";

        // The word by which a dialog finds a thing.
        private const string NAME_IN_DIALOGS = "sequence";
        private const string FOR_SKILL = "anox_worldskill_active";
        private const string HANG = "specialon";
        private const string FALL = "specialoff";
        private const float SCREEN_WIDTH = 640f;
        private const float SCREEN_HEIGHT = 480f;

        private readonly Level level;
        private readonly IDialogsRun dialogs;
        private readonly ILeaderAheadRun ahead;
        private readonly Holds holds;
        private readonly IKeys keys;
        private readonly IMachine machine;
        private readonly Takings takings;
        private readonly Harvest harvest;
        private readonly FoundLines screen;
        private readonly MissingLog missing;

        public SkillRun(
            Level level, IDialogsRun dialogs, ILeaderAheadRun ahead, Holds holds, IKeys keys, IMachine machine,
            Takings takings, Harvest harvest, FoundLines screen, MissingLog missing)
        {
            this.level = level;
            this.dialogs = dialogs;
            this.ahead = ahead;
            this.holds = holds;
            this.keys = keys;
            this.machine = machine;
            this.takings = takings;
            this.harvest = harvest;
            this.screen = screen;
            this.missing = missing;
        }

        // Whether the player is just walking about, and nothing else has him.
        private bool IsWalkingAbout
        {
            get
            {
                foreach (WindowPage page in dialogs.Pages())
                {
                    if ((page.Traits & (WindowTraits.Aside | WindowTraits.Subtitle)) == WindowTraits.None)
                    {
                        return false;
                    }
                }

                Holder ofLeader = holds.Of(Things.Leader);
                Holder ofKeys = holds.Of(Things.Keys);
                return ofLeader != Holder.Battle && ofLeader != Holder.Scene
                    && ofKeys != Holder.Photographing && ofKeys != Holder.Menu && ofKeys != Holder.Tool;
            }
        }

        public void PickUp(Entity thing)
        {
            if (level.Leader != null)
            {
                takings.Begin(level.Leader, thing);
            }
        }

        public void Tick()
        {
            takings.Tick();
            harvest.Tick();
        }

        public void Frame() => ahead.IsForSkill = dialogs.Number(FOR_SKILL) != 0.0;

        public void Paint(List<Cutout> to) => screen.Paint(to);

        /// <summary>The level is left: who is taking something is let go, and the screen is empty.</summary>
        public void End()
        {
            takings.End();
            screen.Clear();
        }

        /// <summary>"pickup_getitem who name"</summary>
        public void PickUp(ICall call)
        {
            if (takings.IsBusy || call.Count < 2)
            {
                return;
            }

            int number = (int)call.Number(0);
            // The number 0 is the world's, and that of a variable which nobody has set.
            Entity taker = number == 0 ? null : level.Find(number);
            if (taker == null)
            {
                missing.Add(PICK_UP, $"entity {number}");
                return;
            }

            string name = call.Text(1);
            Entity thing = FindThing(name);
            if (thing == null)
            {
                missing.Add(PICK_UP, $"thing \"{name}\"");
                return;
            }

            takings.Begin(taker, thing);
        }

        /// <summary>"getbug" for the nest that was clicked on, or "getbug kind count"</summary>
        public void GetBug(ICall call)
        {
            if (call.Count == 0)
            {
                harvest.GetBug();
            }
            else if (call.Count >= 2)
            {
                harvest.CatchBug(call.Text(0), (int)call.Number(1));
            }
        }

        /// <summary>"getflower"</summary>
        public void GetFlower() => harvest.GetFlower();

        /// <summary>"checkgamestate v"</summary>
        public void CheckGameState(ICall call) => call.Answer(0, IsWalkingAbout ? 1 : 0);

        /// <summary>"getbuttonstate button v"</summary>
        public void GetButtonState(ICall call)
        {
            ButtonState button = keys.Button(call.Word(0));
            call.Answer(1, button.IsHeld || button.WasPressed || button.WasReleased ? 1 : 0);
        }

        /// <summary>"reset specialon" and "reset specialoff"</summary>
        public void Reset(ICall call)
        {
            string what = call.Word(0);
            if (what.Equals(HANG, StringComparison.OrdinalIgnoreCase))
            {
                level.Leader?.Take(Driver.Still);
            }
            else if (what.Equals(FALL, StringComparison.OrdinalIgnoreCase))
            {
                level.Leader?.LetGo(Driver.Still);
            }
        }

        /// <summary>"setmousepos x y"</summary>
        public void SetPointer(ICall call)
        {
            if (call.Count >= 2)
            {
                var fromMiddle = new Vector2((float)call.Number(0), (float)call.Number(1));
                machine.MovePointer(new Vector2(SCREEN_WIDTH, SCREEN_HEIGHT) / 2f + fromMiddle);
            }
        }

        private Entity FindThing(string name)
        {
            foreach (Entity entity in level.Entities)
            {
                if (entity.IsNamed(NAME_IN_DIALOGS, name))
                {
                    return entity;
                }
            }

            return null;
        }
    }
}
