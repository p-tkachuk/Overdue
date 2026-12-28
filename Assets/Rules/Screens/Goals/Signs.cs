using System;
using System.Collections.Generic;
using Overdue.Files;
using Overdue.Holding;
using Overdue.Orders;
using Overdue.Painting;
using Overdue.Showing;
using Overdue.Stories;
using Overdue.Timing;

namespace Overdue.Screens
{
    /// <summary>
    /// What the screen tells of by itself while the game goes on: a new goal, and who has reached a new level.
    /// </summary>
    public sealed class Signs : ISigns
    {
        // A number of the story: a dialog shows something on the screen.
        private const string HAS_SCREEN = "anox_interface_active";

        private readonly IStoryOrders orders;
        private readonly IGameTexts texts;
        private readonly IMachine machine;
        private readonly Clock clock;
        private readonly Holds holds;
        private readonly Func<bool> isAnswerWanted;
        private readonly GoalSign goal;
        private readonly LevelLines levels;

        private Story story;

        /// <param name="isAnswerWanted">Whether a window of a dialog is open that waits for the player.</param>
        public Signs(
            IStoryOrders orders, IPainter painter, IGameTexts texts, IMachine machine, Clock clock, Holds holds,
            Func<bool> isAnswerWanted)
        {
            this.orders = orders;
            this.texts = texts;
            this.machine = machine;
            this.clock = clock;
            this.holds = holds;
            this.isAnswerWanted = isAnswerWanted;
            goal = new GoalSign(painter, machine);
            levels = new LevelLines(painter, clock);
        }

        public void Begin(Story story)
        {
            this.story = story;
            goal.Drop();
            levels.Clear();
        }

        public void Frame()
        {
            if (orders.TakeNews())
            {
                goal.Raise();
            }

            Holder leading = holds.Of(Things.Leader);
            goal.Frame(
                clock.RealSeconds,
                leading >= Holder.Battle || isAnswerWanted() || story.Variables.Number(HAS_SCREEN) == 1.0);
            if (leading != Holder.Battle)
            {
                TellOfLevels();
            }
        }

        public void Paint(List<Cutout> to)
        {
            goal.Paint(to);
            levels.Paint(to);
        }

        private void TellOfLevels()
        {
            foreach (Member member in story.Party.Members)
            {
                if (member.Level != member.ToldLevel)
                {
                    ScreenSounds.Play(machine, ScreenSounds.LEVEL);
                    if (member.Level > member.ToldLevel)
                    {
                        levels.Add(texts.Text("GainedLevel", member.Name));
                    }

                    member.ToldLevel = member.Level;
                }
            }

            foreach (Member other in story.Party.Others)
            {
                other.ToldLevel = other.Level;
            }
        }
    }
}
