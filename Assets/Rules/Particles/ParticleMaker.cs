using System;
using System.Collections.Generic;
using Overdue.Chance;
using Overdue.Files;
using Overdue.Levels;
using Overdue.Models;
using Overdue.Pictures;
using Overdue.Showing;
using Overdue.Timing;

namespace Overdue.Particles
{
    /// <summary>Lets smoke, sparks and rain fly in a level: plumes, which scripts describe, and sprays.</summary>
    public sealed class ParticleMaker : IParticles
    {
        private const string SPRAY_PICTURES = "SpritePictures";

        private readonly IKept<Picture> pictures;
        private readonly Clock clock;
        private readonly Scripts scripts;
        private readonly SprayPictures sprayPictures;
        private readonly Paints paints;
        private readonly Plumes plumes;
        private readonly Sprays sprays;
        private Level level;

        // The number of the last entity that was taken up. The numbers of later ones are higher.
        private int lastNumber;

        public ParticleMaker(
            IGameFiles files, IGameTexts texts, IKept<IModel> models, IModels names, IKept<Picture> pictures,
            Clock clock, Dice dice, Action<string> log)
        {
            this.pictures = pictures;
            this.clock = clock;
            scripts = new Scripts(files, log);
            sprayPictures = new SprayPictures(texts.Table(SPRAY_PICTURES));
            paints = new Paints(pictures);
            plumes = new Plumes(scripts, paints, models, names, dice);
            sprays = new Sprays(sprayPictures, paints, dice, log);
        }

        public void Ahead(Level level)
        {
            foreach (Entity entity in level.Entities)
            {
                foreach (Plume plume in entity.Plumes ?? PlumeWords.Read(entity))
                {
                    Ahead(plume.Script);
                }

                SprayRow row = Sprays.RowOf(entity, out SprayKind _);
                string picture = row != null ? sprayPictures.NameOf(row.Picture) : null;
                if (picture != null)
                {
                    pictures.Ahead(picture);
                }
            }
        }

        public void Ahead(string script)
        {
            Script read = scripts.Get(script);
            if (read == null)
            {
                return;
            }

            foreach (Generator generator in read.Generators)
            {
                pictures.Ahead(generator.Picture);
            }
        }

        public void Enter(Level level)
        {
            Leave();
            this.level = level;
            TakeUpNew();
        }

        public void Leave()
        {
            level = null;
            lastNumber = -1;
            plumes.Clear();
            sprays.Clear();
            paints.Clear();
        }

        public void Frame(in Eye eye, ICollection<Patch> patches)
        {
            if (level == null)
            {
                return;
            }

            TakeUpNew();
            plumes.Pass(level, clock.Seconds, clock.Share);
            if (clock.Seconds > 0f)
            {
                sprays.Pass(level, clock.Seconds, clock.Share);
            }

            var axes = new Axes(eye.Angles);
            plumes.Show(axes, patches);
            sprays.Show(eye, axes, patches);
        }

        public void Start(Entity entity, Plume plume)
        {
            if (IsHere(entity))
            {
                plumes.Start(entity, plume);
            }
        }

        public void Stop(Entity entity, int number = 0)
        {
            if (IsHere(entity))
            {
                plumes.Stop(entity, number);
            }
        }

        public void Hurry(Entity entity, int number, float seconds)
        {
            // Written so that what is no number does nothing either.
            if (seconds > 0f && IsHere(entity))
            {
                plumes.Hurry(entity, number, seconds, clock.Share);
            }
        }

        public void Spray(Entity entity, string name, string digits)
        {
            if (IsHere(entity))
            {
                sprays.Start(entity, name, digits);
            }
        }

        public void EndSpray(Entity entity, string name = null)
        {
            if (IsHere(entity))
            {
                sprays.End(entity, name);
            }
        }

        // Whether an entity is in the level. What it has by itself runs then.
        private bool IsHere(Entity entity)
        {
            if (level == null || level.Find(entity.Number) != entity)
            {
                return false;
            }

            TakeUpNew();
            return true;
        }

        // Takes up all that were made since the last time. They are the last in the level.
        private void TakeUpNew()
        {
            IReadOnlyList<Entity> entities = level.Entities;
            int next = entities.Count;
            while (next > 0 && entities[next - 1].Number > lastNumber)
            {
                next--;
            }

            for (; next < entities.Count; next++)
            {
                Entity entity = entities[next];
                lastNumber = entity.Number;
                plumes.TakeUp(entity);
                sprays.TakeUp(entity);
            }
        }
    }
}
