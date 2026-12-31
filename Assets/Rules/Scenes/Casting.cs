using System;
using System.Collections.Generic;
using System.Numerics;
using Overdue.Levels;

namespace Overdue.Scenes
{
    /// <summary>Gives the actors of scripts somebody of the level, and lets go of him again.</summary>
    internal sealed class Casting
    {
        private const string CLASS = "classname";
        private const string IS_SCALED = "newscaling";
        private const string YES = "1";

        // What one who is in a scene does when it asks nothing else of him.
        private const string STANDING = "amb_a";

        private readonly Level level;
        private readonly PlayingScripts playing;
        private readonly Surroundings around;
        private readonly LevelEffects effects;

        public Casting(Level level, PlayingScripts playing, Surroundings around, LevelEffects effects)
        {
            this.level = level;
            this.playing = playing;
            this.around = around;
            this.effects = effects;
        }

        // How everybody stands is for the battle to say then.
        private bool IsBattle => around.Fight != null;

        /// <summary>
        /// Whom an actor has; null for nobody. One who has been removed from the level is with nobody.
        /// </summary>
        public Grip GripOf(Role role)
        {
            if (role.Grip != null && !level.Has(role.Grip.Entity))
            {
                role.Grip = null;
            }

            return role.Grip;
        }

        /// <param name="actor">Any number. One that is no actor has nobody.</param>
        public Grip GripOf(Cast cast, int actor) => Cast.IsActor(actor) ? GripOf(cast[actor]) : null;

        /// <summary>
        /// Gives an actor somebody who is in the level, for whom he lets go of the one he had. He gets nobody when
        /// another script has him for itself.
        /// </summary>
        /// <returns>Whether he has him now.</returns>
        public bool TryGive(ScriptRun run, int actor, Entity entity, Way way)
        {
            Role role = run.Cast[actor];
            if (playing.HasForItself(entity, run))
            {
                around.Log.Say($"{run.Name}: another script has the {Finder.ClassOf(entity)} {entity.Number}.");
                LetGo(role);
                return false;
            }

            // One who was made for the script goes with it, also when it then finds him by his class.
            Role before = run.Cast.FindForItself(entity);
            Grip grip = before != null && (before != role || before.Grip.IsMade) ? before.Grip : null;
            if (grip != null)
            {
                before.Grip = null;
            }

            LetGo(role);
            if (grip != null)
            {
                grip.PassOn(way);
            }
            else
            {
                grip = Grip.On(entity, way);
            }

            if (!IsBattle)
            {
                entity.Animation.Own = STANDING;
            }

            entity.Take(Driver.Scene);
            role.Grip = grip;
            return true;
        }

        /// <summary>Makes somebody for an actor, where he is. If that cannot be done he has nobody.</summary>
        public void Make(ScriptRun run, int actor, string name)
        {
            Role role = run.Cast[actor];
            LetGo(role);
            var words = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase) { [CLASS] = name };
            if (run.Playback.IsScaled(actor))
            {
                words[IS_SCALED] = YES;
            }

            var angles = new Vector3(0f, run.Playback.AnglesOf(actor).Y, 0f);
            Entity made = around.Levels.Make(level, words, run.Playback.PlaceOf(actor), angles);
            if (made == null)
            {
                around.Log.Say($"{run.Name}: nothing can be made of the class {name}.");
                return;
            }

            made.IsOfScript = true;
            made.Take(Driver.Scene);
            role.Grip = Grip.OnMade(made);
        }

        /// <summary>
        /// An actor has nobody any more. Whoever he had stays where he is and gets back what he had before, or is
        /// removed if he was made for the script. A thing in somebody's hand is where its script had it.
        /// </summary>
        public void LetGo(Role role)
        {
            Grip grip = GripOf(role);
            role.Grip = null;
            if (grip == null)
            {
                return;
            }

            Entity entity = grip.Entity;
            effects.Hands.LetGo(grip);
            if (grip.IsMade && !grip.Stays)
            {
                level.Remove(entity);
                return;
            }

            if (!grip.IsMade)
            {
                entity.MoveTo(entity.Place, new Vector3(0f, entity.Angles.Y, 0f));
                grip.Kept.GiveBack(entity, !grip.KeepsModel, !IsBattle);
                effects.Lamps.GiveBack(entity, grip.Kept.Lighting);
            }

            if (!playing.Has(entity))
            {
                entity.LetGo(Driver.Scene);
            }
        }

        /// <param name="but">Who is not let go of; null to let go of all.</param>
        public void LetGoOfAll(Cast cast, Entity but = null)
        {
            for (int actor = 0; actor < cast.Count; actor++)
            {
                if (but == null || cast[actor].Grip?.Entity != but)
                {
                    LetGo(cast[actor]);
                }
            }
        }
    }
}
