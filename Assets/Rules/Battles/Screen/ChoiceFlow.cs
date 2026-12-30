using System.Numerics;
using Overdue.Settings;

namespace Overdue.Battles
{
    /// <summary>
    /// How a choice goes on, whether by the pointer or by keys: from a command over lists and targets to a turn, or
    /// back.
    /// </summary>
    internal sealed class ChoiceFlow
    {
        private readonly ChoiceState state;
        private readonly ChoiceUp up;
        private readonly ChoiceAsked asked;
        private readonly ChoiceRun run;
        private readonly ChoiceCommands commands;
        private readonly ChoiceStart start;
        private readonly ChoiceDevices devices;
        private readonly ChoiceTaken taken;
        private readonly ChoiceAim aim;
        private readonly ChoiceAiming aiming;
        private readonly ChoiceSounds sounds;
        private readonly Choices choices;

        public ChoiceFlow(
            ChoiceState state, ChoiceUp up, ChoiceAsked asked, ChoiceRun run, ChoiceCommands commands,
            ChoiceStart start, ChoiceDevices devices, ChoiceTaken taken, ChoiceAim aim, ChoiceAiming aiming,
            ChoiceSounds sounds, Choices choices)
        {
            this.state = state;
            this.up = up;
            this.asked = asked;
            this.run = run;
            this.commands = commands;
            this.start = start;
            this.devices = devices;
            this.taken = taken;
            this.aim = aim;
            this.aiming = aiming;
            this.sounds = sounds;
            this.choices = choices;
        }

        /// <summary>
        /// Whether it is aimed so that somebody can be chosen, who need not be the one at whom it is aimed. It can be
        /// so without anybody who is asked.
        /// </summary>
        public bool IsAimedAtTarget => up.Stage == ChoosingOf.Target && aim.IsOpenAtSomebody;

        /// <summary>Whether a step can be chosen now.</summary>
        public bool CanStep => state.Asked != null && aim.Spot != null;

        /// <summary>A battle begins. Neither course nor view hears of what is cut off by that.</summary>
        public void Begin()
        {
            run.Begin();
            Clear();
        }

        /// <summary>One frame without a fight: what was being chosen is cut off.</summary>
        public void Rest()
        {
            run.LetGo();
            Clear();
            aim.Rest();
        }

        /// <summary>One frame of a fight: whether the choice still goes on, and who is asked.</summary>
        /// <param name="pointer">Null while it is not for the battle.</param>
        public void Follow(Vector2? pointer)
        {
            if (run.WasEnded)
            {
                run.LetGo();
                state.Stage = ChoosingOf.Command;
                aim.Drop();
            }

            asked.Follow(pointer);
            if (state.Asked == null && run.GoesOn)
            {
                run.GiveUp();
                Leave();
            }
        }

        /// <summary>The player gives a command to who is asked.</summary>
        /// <param name="isByNumber">Then it is also aimed at once, where nothing has to be taken first.</param>
        public void Start(Deed deed, bool isByNumber)
        {
            Fighter user = state.Asked;
            if (commands.Fails(deed, user))
            {
                sounds.Fail();
                return;
            }

            if (deed == Deed.Use)
            {
                Choose(Turn.Use(user, user.Spot), true);
                return;
            }

            if (deed == Deed.Move && !isByNumber)
            {
                state.Battle.StepClicks++;
            }

            sounds.Select();
            run.Start(user);
            aiming.Start();
            start.Begin(deed, isByNumber);
        }

        /// <summary>The player takes a row of the list that is up.</summary>
        /// <param name="isByNumber">Then there need not be such a row, and it is also aimed at once.</param>
        /// <returns>Whether it goes on to targets.</returns>
        public bool TakeRow(int place, bool isByNumber)
        {
            ChoicePlanOfList plan = state.Rows.Take(state.Asked, place);
            if (plan == null)
            {
                return false;
            }

            aiming.Take(plan);
            if (isByNumber)
            {
                aiming.AimAtFirst(plan);
            }

            return true;
        }

        /// <summary>
        /// It is to be done to him, whoever is aimed at. When it cannot be done the targets stay up. Nothing happens
        /// while nobody is asked.
        /// </summary>
        public void ChooseAt(Fighter target)
        {
            if (state.Asked == null)
            {
                return;
            }

            ChoicePlan plan = state.Plan;
            Turn turn = plan.TurnAt(state.Asked, target);
            if (turn == null)
            {
                if (plan.IsHeard)
                {
                    sounds.Fail();
                }

                // What was taken stays, as the targets do: he can try again.
                run.Fail();
                aim.Drop();
                ForgetMarks();
                return;
            }

            Choose(turn, plan.IsHeard);
            taken.Drop(plan.Kind);
            if (plan.Kind == ChoiceKind.Skill)
            {
                aim.WholeSide = null;
            }
        }

        /// <summary>He is to step to the spot at which it is aimed.</summary>
        public void ChooseStep() => Choose(Turn.Step(state.Asked, aim.Spot), true);

        /// <summary>
        /// Back to the commands, or from them to those of the next one. A choice that has begun is given up, also when
        /// it is one that the end of an earlier battle has cut off.
        /// </summary>
        public void GoBack()
        {
            if (state.Asked != null && run.HasBegun)
            {
                run.GiveUp();
            }

            if (state.Stage == ChoosingOf.Command && !up.IsLooking)
            {
                asked.Next();
            }

            Leave();
        }

        // Nothing is aimed at or taken any more, and it is about commands. But while the player only looks at somebody
        // the stage stays, with what was taken for it, as it is up again behind the look.
        private void Leave()
        {
            if (!up.IsLooking)
            {
                if (state.Stage == ChoosingOf.Target)
                {
                    taken.Clear();
                }

                state.Stage = ChoosingOf.Command;
            }

            aim.Drop();
            aim.WholeSide = null;
            if (choices.MendsLeftoverAim)
            {
                aim.IsKind = false;
            }

            devices.Forget();
        }

        private void Choose(Turn turn, bool isHeard)
        {
            if (isHeard)
            {
                sounds.Select();
            }

            run.Choose(turn);
            Clear();
        }

        // Nobody is asked until the next frame. In the game, what was taken stays when the end of the battle or a change
        // of the party cuts the choice off: then a strike that is left keeps everybody from stepping, and a skill for a
        // whole side lets one strike whom he cannot reach. The marks on a whole side stay too, also after a thing that
        // was used on all, and so does their color.
        private void Clear()
        {
            state.Stage = ChoosingOf.Command;
            state.Asked = null;
            aim.Drop();
            if (choices.MendsLeftoverAim)
            {
                taken.Clear();
            }

            ForgetMarks();
        }

        // In the game they stay when nobody is aimed at any more.
        private void ForgetMarks()
        {
            if (choices.MendsLeftoverAim)
            {
                aim.WholeSide = null;
                aim.IsKind = false;
            }
        }
    }
}
