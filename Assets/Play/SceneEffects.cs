using Overdue.Particles;
using Overdue.Scenes;

namespace Overdue.Play
{
    /// <summary>Whom scenes ask for what one hears and sees for a moment.</summary>
    internal static class SceneEffects
    {
        public static EffectParts Of(Parts parts, SoundTurn sounds, IParticles particles) => new EffectParts
        {
            Sounds = sounds.Sounds,
            Music = sounds.Music,
            Voices = sounds.Voices,
            Faces = sounds.Faces,
            Particles = particles,
            ModelLights = parts.ModelLights,
            Models = parts.Models,
            ModelNames = parts.ModelFiles,
            Pictures = parts.Pictures,
            Texts = parts.Texts,
            Dice = parts.Dice,
        };
    }
}
