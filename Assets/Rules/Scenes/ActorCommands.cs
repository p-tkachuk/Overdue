using System;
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

        private readonly Surroundings around;

        public ActorCommands(Surroundings around)
        {
            this.around = around;
        }

        public void AddTo(CommandBook book)
        {
            AddForRole(book, "floor", (role, command) => role.IsOnFloor = command.Whole(0) != 0);
            AddForRole(book, "antiroll", (role, command) => role.IsRollTurned = command.Whole(0) != 0);
            AddForRole(book, "rotv", (role, command) => role.Spin.SetSpeed(command.Three(0)));
            AddForRole(book, "rota", (role, command) => role.Spin.SetChange(command.Three(0)));
            AddForRole(book, "rotclear", (role, command) => role.Spin.Clear());

            book.AddForSomebody("hidden", (run, grip, command) => Hide(grip.Entity, command.Whole(0) != 0));
            book.AddForSomebody("swapmdl", (run, grip, command) => SwapModel(grip, command));
            book.AddForSomebody("markmonster", (run, grip, command) => Keep(grip));
            foreach (string name in ANIMATIONS)
            {
                book.AddForSomebody(name, (run, grip, command) => Animate(grip.Entity.Animation, command));
            }
        }

        private static void AddForRole(CommandBook book, string name, Action<Role, ICutsceneCommand> command) =>
            book.Add(name, (run, asked) => command(run.Cast[asked.Actor], asked));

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

        // A battle has one more who fights then.
        private void Keep(Grip grip)
        {
            grip.Stays = true;
            around.Fight?.Mark(grip.Entity);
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
