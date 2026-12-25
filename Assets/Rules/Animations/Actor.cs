using Overdue.Levels;
using Overdue.Models;
using Overdue.Settings;

namespace Overdue.Animations
{
    /// <summary>Somebody or something in a level, and what it shows of its model.</summary>
    internal sealed class Actor
    {
        private const int NESTS_FRAME = 0;

        private readonly Repertoires repertoires;
        private readonly Playback playback = new Playback();
        private readonly ByRequest byRequest;
        private readonly ByMovement byMovement;

        // What its look says of the model, and the file that this means; null for none.
        private string model;
        private string path;

        // What the model can do; null as long as it has none that can be read.
        private Repertoire repertoire;

        // Whether it has shown nothing yet, and whether it goes by what it was asked for.
        private bool isNew = true;
        private bool isAsked;

        /// <param name="share">How far the time is from the last tick to the next.</param>
        public Actor(Entity entity, float share, Cast cast, Ground ground, Repertoires repertoires, Choices choices)
        {
            Entity = entity;
            this.repertoires = repertoires;
            Track = new Track(entity, share);
            byRequest = new ByRequest(entity.Animation, playback);
            byMovement = new ByMovement(entity, playback, new Bearing(entity, ground, cast), choices);
        }

        public Entity Entity { get; }

        public Track Track { get; }

        /// <summary>Whether it walked or ran in the last frame, by how it moved.</summary>
        public bool IsWalking => repertoire != null && !isNew && !isAsked && byMovement.IsWalking;

        /// <summary>How much of a round it has done since it began to walk or run.</summary>
        public float Steps => IsWalking ? byMovement.Steps : 0f;

        /// <summary>What its model can do as its look has it now; null without a model.</summary>
        public Repertoire Repertoire => Entity.Look.Model == model ? repertoire : repertoires.Of(Entity.Look.Model);

        /// <summary>Goes on by a frame, and shows what comes of it. The first one only shows how it begins.</summary>
        public void Play(double seconds)
        {
            bool isOther = TakeModel();
            if (repertoire == null)
            {
                ByRequest.SkipWhatIsPlayedOnce(Entity.Animation);
                isNew = true;
                return;
            }

            if (seconds > 0 || isNew || isOther)
            {
                if (Entity.Animation.IsAsked)
                {
                    PlayByRequest(isNew ? 0 : seconds, isOther);
                }
                else
                {
                    PlayByMovement(seconds);
                }

                isAsked = Entity.Animation.IsAsked;
                isNew = false;
            }

            bool isNest = Entity.Kind != null && Entity.Kind.Nature == Nature.Nest;
            Entity.Look.Moment = isNest ? new Moment(NESTS_FRAME) : playback.Moment;
        }

        private void PlayByRequest(double seconds, bool isOther)
        {
            if (isNew || !isAsked)
            {
                byRequest.Begin(repertoire);
            }
            else if (isOther)
            {
                byRequest.BeginAgain(repertoire);
            }

            byRequest.Play(repertoire, seconds);
        }

        private void PlayByMovement(double seconds)
        {
            if (isNew || isAsked)
            {
                byMovement.Begin(isNew);
            }
            else if (seconds > 0)
            {
                byMovement.Play(Track, seconds);
            }
            else
            {
                byMovement.ShowAgain();
            }
        }

        // Whether it has another model than in the frame before. The same one with another look is none.
        private bool TakeModel()
        {
            if (Entity.Look.Model == model)
            {
                return false;
            }

            model = Entity.Look.Model;
            string next = repertoires.PathOf(model);
            if (next == path)
            {
                return false;
            }

            path = next;
            repertoire = repertoires.Get(path);
            if (repertoire != null)
            {
                playback.Forget(repertoire.FrameCount);
                byMovement.Take(repertoire);
            }

            return true;
        }
    }
}
