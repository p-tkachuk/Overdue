using Overdue.Animations;
using Overdue.Collision;
using Overdue.Levels;
using Overdue.Maps;
using Overdue.Models;

namespace Overdue.Saves
{
    /// <summary>Reads the game's save files. It keeps nothing of them.</summary>
    public sealed class SaveFiles : ISaves
    {
        private readonly LevelMaker levels;

        /// <param name="kinds">Asked for the kinds of all that is in a save.</param>
        /// <param name="lights">Asked for the lamp of the world.</param>
        /// <param name="weathers">Asked for the weather that a map begins with.</param>
        /// <param name="collision">Asked for the space of a level that is made.</param>
        /// <param name="animations">Asked for the names of sequences.</param>
        public SaveFiles(
            IKinds kinds, IModelLights lights, IWeathers weathers, ICollision collision, IAnimations animations)
        {
            levels = new LevelMaker(new EntityMaker(kinds, animations), lights, weathers, collision);
        }

        public ISave Read(byte[] file) => new SaveFile(new SaveContents(Packing.Unpack(file)), levels);
    }
}
