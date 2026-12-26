using Overdue.Chance;
using Overdue.Files;
using Overdue.Models;
using Overdue.Particles;
using Overdue.Pictures;
using Overdue.Sounds;

namespace Overdue.Scenes
{
    /// <summary>
    /// The other parts that scenes ask for what one hears and sees for a moment. Filled by who makes a
    /// <see cref="ScenePlayer"/>.
    /// </summary>
    public sealed class EffectParts
    {
        public ISounds Sounds { get; set; }

        /// <summary>The place that plays the music of the levels.</summary>
        public IMusic Music { get; set; }

        public IVoices Voices { get; set; }

        public IFaces Faces { get; set; }

        public IParticles Particles { get; set; }

        public IModelLights ModelLights { get; set; }

        /// <summary>The models by their files' paths.</summary>
        public IKept<IModel> Models { get; set; }

        /// <summary>Tells the path of a model from what the level's record has for it.</summary>
        public IModels ModelNames { get; set; }

        public IKept<Picture> Pictures { get; set; }

        public IGameTexts Texts { get; set; }

        public Dice Dice { get; set; }
    }
}
