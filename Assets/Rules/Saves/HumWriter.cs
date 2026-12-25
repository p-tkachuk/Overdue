namespace Overdue.Saves
{
    /// <summary>Writes the sounds that entities make all the time, or as long as they are on their way.</summary>
    internal sealed class HumWriter
    {
        private readonly SoundNames sounds;

        public HumWriter(SoundNames sounds)
        {
            this.sounds = sounds;
        }

        /// <summary>For all but those that make their sound on their way alone.</summary>
        public void Write(EntityChange change)
        {
            string hum = NameOf(change.Now.Hum);
            if (hum == NameOf(change.Was.Hum))
            {
                return;
            }

            if (hum == null)
            {
                Put(change, default);
            }
            else if (sounds.NumberOf(hum) is int sound && sound != 0)
            {
                int bits = change.Class == Classes.WHEEL ? SoundNumber.OF_WHEEL : SoundNumber.LASTING;
                Put(change, new SoundNumber(change.Saved, sound, bits));
            }
        }

        /// <summary>
        /// For a door, a button, a lift and a train, together with the rest of what they do. Which sound it is stands
        /// in the block.
        /// </summary>
        public static void WriteOfWay(EntityChange change, bool isOnWay)
        {
            SoundNumber sound = isOnWay && NameOf(change.Now.Hum) != null
                ? new SoundNumber(
                    change.Saved, change.Saved.Numbers.Whole(EntityPlaces.SOUND_OF_WAY), SoundNumber.OF_WAY)
                : default;
            sound.Write(change.Numbers, EntityPlaces.WAY_SOUND, EntityPlaces.WAY_SOUND_LOST);
            Put(change, default);
        }

        private static void Put(EntityChange change, SoundNumber sound) =>
            sound.Write(change.Numbers, EntityPlaces.SOUND, EntityPlaces.SOUND_LOST);

        // A sound without a name is none.
        private static string NameOf(string hum) => string.IsNullOrEmpty(hum) ? null : hum;
    }
}
