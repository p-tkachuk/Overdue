using System;
using System.Numerics;
using Overdue.Cutscenes;
using Overdue.Levels;

namespace Overdue.Scenes
{
    /// <summary>
    /// The commands about an actor, and about whomever he has: how he stands, turns, looks and is animated.
    /// </summary>
    internal sealed class ActorCommands
    {
        private const string FOR_GOOD = "permanent";

        private static readonly string[] ANIMATIONS = { "animonce", "animloop", "animhold", "animframe", "animclear" };

        private readonly Casting casting;
        private readonly Surroundings around;

        public ActorCommands(Casting casting, Surroundings around)
        {
            this.casting = casting;
            this.around = around;
        }

        public void AddTo(CommandBook book)
        {
            AddForRole(book, "floor", (role, command) => role.IsOnFloor = command.Whole(0) != 0);
            AddForRole(book, "antiroll", (role, command) => role.IsRollTurned = command.Whole(0) != 0);
            AddForRole(book, "rotv", (role, command) => role.Spin.SetSpeed(AnglesIn(command)));
            AddForRole(book, "rota", (role, command) => role.Spin.SetChange(AnglesIn(command)));
            AddForRole(book, "rotclear", (role, command) => role.Spin.Clear());

            AddForSomebody(book, "hidden", (grip, command) => Hide(grip.Entity, command.Whole(0) != 0));
            AddForSomebody(book, "swapmdl", SwapModel);
            AddForSomebody(book, "markmonster", (grip, command) => grip.Stays = true);
            foreach (string name in ANIMATIONS)
            {
                AddForSomebody(book, name, (grip, command) => Animate(grip.Entity.Animation, command));
            }
        }

        private static void AddForRole(CommandBook book, string name, Action<Role, ICutsceneCommand> command) =>
            book.Add(name, (run, asked) => command(run.Cast[asked.Actor], asked));

        // It does nothing while the actor has nobody.
        private void AddForSomebody(CommandBook book, string name, Action<Grip, ICutsceneCommand> command) =>
            book.Add(name, (run, asked) =>
            {
                if (casting.GripOf(run.Cast[asked.Actor]) is Grip grip)
                {
                    command(grip, asked);
                }
            });

        private static Vector3 AnglesIn(ICutsceneCommand command) =>
            new Vector3(command.Real(0), command.Real(1), command.Real(2));

        private static void Hide(Entity entity, bool isHidden)
        {
            entity.Look.IsHidden = isHidden;
            entity.Stops = isHidden ? Stops.Nothing : Stops.Box;
        }

        private static void SwapModel(Grip grip, ICutsceneCommand command)
        {
            grip.Entity.Look.Model = command.Text(0);
            grip.KeepsModel |= Finder.IsSame(command.Text(1), FOR_GOOD);
        }

        private void Animate(Animation animation, ICutsceneCommand command)
        {
            if (!around.Cutscenes.TryGetAnimation(command, out AnimationRequest asked))
            {
                return;
            }

            if (asked.Kind == AnimationKind.Clear)
            {
                animation.Clear();
            }
            else if (around.Animations.NameOf(asked.Group, asked.Letter) is string sequence)
            {
                animation.Ask(new Act(sequence, KindOf(asked.Kind), asked.IsAtOnce, asked.Frame));
            }
        }

        private static ActKind KindOf(AnimationKind kind) => kind switch
        {
            AnimationKind.Loop => ActKind.Loop,
            AnimationKind.Hold => ActKind.Hold,
            AnimationKind.Frame => ActKind.Frame,
            _ => ActKind.Once,
        };
    }
}
