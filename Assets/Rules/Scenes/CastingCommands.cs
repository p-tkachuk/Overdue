using System.Numerics;
using Overdue.Cutscenes;
using Overdue.Levels;

namespace Overdue.Scenes
{
    /// <summary>The commands by which an actor gets somebody, or nobody.</summary>
    internal sealed class CastingCommands
    {
        // Where the arguments of a link stand, behind the name.
        private const int MODE = 1;
        private const int AHEAD = 2;
        private const int DISTANCE = 3;

        // Modes of a link by an entry: whether the actor's way begins where he stands. With any other it does if the
        // actor is not past his first place.
        private const int ALWAYS = 1;
        private const int NEVER = 2;

        private const float USUAL_DISTANCE = 100f;

        private const string SOURCE = "source";
        private const string TARGET = "target";

        private readonly Level level;
        private readonly Casting casting;
        private readonly Finder finder;
        private readonly Surroundings around;

        public CastingCommands(Level level, Casting casting, Finder finder, Surroundings around)
        {
            this.level = level;
            this.casting = casting;
            this.finder = finder;
            this.around = around;
        }

        public void AddTo(CommandBook book)
        {
            book.Add("linkent", LinkByEntry);
            book.Add("linkclass", LinkByClass);
            book.Add("relent", LinkOneOfTwo);
            book.Add("newent", (run, command) => Make(run, command.Actor, command.Text(0)));
            book.Add("dupent", MakeAnother);
            book.Add("unlink", (run, command) => casting.LetGo(run.Cast[command.Actor]));
        }

        private void LinkByEntry(ScriptRun run, ICutsceneCommand command)
        {
            string entry = command.Text(0);
            if (!Finder.IsOfParty(entry) && FoundBefore(run, command) is Entity had
                && Finder.IsSame(Finder.EntryOf(had), entry))
            {
                return;
            }

            if (TryGive(run, command, finder.ByEntry(entry), Way.Entry, out Entity entity)
                && command.Whole(MODE) != NEVER)
            {
                run.Playback.Anchor(command.Actor, entity.Place, command.Whole(MODE) == ALWAYS);
                PutAhead(run, command, entity);
            }
        }

        private void LinkByClass(ScriptRun run, ICutsceneCommand command)
        {
            string name = command.Text(0);
            if (FoundBefore(run, command) is Entity had && Finder.IsSame(Finder.ClassOf(had), name))
            {
                return;
            }

            Link(run, command, finder.ByClass(name), Way.Class);
        }

        private void LinkOneOfTwo(ScriptRun run, ICutsceneCommand command)
        {
            string which = command.Text(0);
            Entity found = Finder.IsSame(which, SOURCE) ? run.Order.Source
                : Finder.IsSame(which, TARGET) ? run.Order.Target : null;
            Link(run, command, level.Has(found) ? found : null, Way.Pair);
        }

        private void Link(ScriptRun run, ICutsceneCommand command, Entity found, Way way)
        {
            if (TryGive(run, command, found, way, out Entity entity))
            {
                run.Playback.Anchor(command.Actor, entity.Place, command.Whole(MODE) != 0);
                PutAhead(run, command, entity);
            }
        }

        // Whom the actor has already, if a command like this one has found him.
        private Entity FoundBefore(ScriptRun run, ICutsceneCommand command)
        {
            Grip grip = casting.GripOf(run.Cast[command.Actor]);
            return grip != null && (grip.Way == Way.Entry || grip.Way == Way.Class) ? grip.Entity : null;
        }

        private bool TryGive(ScriptRun run, ICutsceneCommand command, Entity found, Way way, out Entity entity)
        {
            entity = found;
            if (found == null)
            {
                around.Log.Say($"{run.Name}: nobody is found for {command.Name}={command.Text(0)}.");
                return false;
            }

            return casting.TryGive(run, command.Actor, found, way);
        }

        // Another actor, if the command names one, is put before him, the way he faces.
        private void PutAhead(ScriptRun run, ICutsceneCommand command, Entity entity)
        {
            int actor = command.Whole(AHEAD) - 1;
            if (Cast.IsActor(actor))
            {
                float distance = command.Real(DISTANCE);
                Vector3 ahead = around.Cutscenes.DirectionOf(new Vector3(0f, entity.Angles.Y, 0f));
                run.Playback.Put(actor, entity.Place + ahead * (distance > 0f ? distance : USUAL_DISTANCE));
            }
        }

        private void MakeAnother(ScriptRun run, ICutsceneCommand command)
        {
            Grip grip = casting.GripOf(run.Cast, command.Whole(0) - 1);
            if (grip == null)
            {
                around.Log.Say($"{run.Name}: actor {command.Text(0)} has nobody of whom there could be another one.");
            }
            else
            {
                Make(run, command.Actor, Finder.ClassOf(grip.Entity) ?? "");
            }
        }

        private void Make(ScriptRun run, int actor, string name)
        {
            Grip grip = casting.GripOf(run.Cast[actor]);
            if (grip == null || !Finder.IsSame(Finder.ClassOf(grip.Entity), name))
            {
                casting.Make(run, actor, name);
            }
        }
    }
}
