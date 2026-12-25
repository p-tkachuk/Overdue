using Overdue.Levels;

namespace Overdue.Sounds
{
    /// <summary>
    /// The faces of a level: which <see cref="Models.FaceChannel"/> opens and shuts, and how fast. Kept by the part
    /// Sounds, which writes <see cref="Look.Face"/>. Voices ask it, and scenes. A rate is the share of a whole opening
    /// that goes by in a second.
    /// </summary>
    public interface IFaces
    {
        /// <summary>Opens a channel evenly, from where it is up to a share, which it then keeps.</summary>
        /// <param name="share">From 0 to 1.</param>
        void Open(Entity whose, int channel, float rate, float share = 1f);

        /// <summary>Opens a channel to a share at once, and shuts it evenly from there.</summary>
        void Shut(Entity whose, int channel, float rate, float share = 1f);

        /// <summary>
        /// Shuts evenly what else is open of the mouth, if the channel is one of the mouth, or else of the rest of the
        /// face.
        /// </summary>
        void ShutOthers(Entity whose, int channel, float rate);

        /// <summary>Shuts a channel at once.</summary>
        void Clear(Entity whose, int channel);

        /// <summary>One frame. Asked by Play before anything is drawn, and after that of <see cref="IVoices"/>.</summary>
        void Frame(Halt halt);

        /// <summary>Lets go of all faces, as the level ends. Asked after <see cref="IVoices.Leave"/>.</summary>
        void Leave();
    }
}
