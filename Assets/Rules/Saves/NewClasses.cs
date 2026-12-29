using Overdue.Levels;

namespace Overdue.Saves
{
    /// <summary>
    /// Writes what the class of an entity without a kind gives to its new block. For what has a way or a message others
    /// are asked.
    /// </summary>
    internal sealed class NewClasses
    {
        // How long a zone rests when its word says nothing, in seconds. One for once has no such time.
        private const float ZONE_RESTS = 0.2f;
        private const float LINE_RESTS = 0.1f;
        private const float FOR_GOOD = -1f;

        private const float PUSHES = 1000f;

        // How a speaker sounds whose word for it cannot be, and how soon it gets lost when that word says nothing.
        private const float USUAL_LOUDNESS = 0.5f;
        private const float FULL_LOUDNESS = 1f;
        private const float USUALLY_LOST = 1f;

        // Such a word says that it does not get lost at all.
        private const float NEVER_LOST = -1f;

        private readonly Level level;
        private readonly NewDeeds deeds;
        private readonly NewSounds sounds;
        private readonly NewWays ways;

        public NewClasses(Level level, SoundNames sounds)
        {
            this.level = level;
            deeds = new NewDeeds(level);
            this.sounds = new NewSounds(sounds);
            ways = new NewWays(level, this.sounds);
        }

        /// <param name="block">Has all that its words say.</param>
        public void Write(NewBlock block)
        {
            deeds.Write(block);
            Draft numbers = block.Numbers;
            switch (block.Class)
            {
                case Classes.DOOR:
                case Classes.TURNING_DOOR:
                case Classes.BUTTON:
                case Classes.LIFT:
                case Classes.LIFT_ZONE:
                    ways.Write(block);
                    break;
                case Classes.TRAIN:
                    NewWheels.WriteTrain(block);
                    if (block.Whole(WordKeys.SOUNDS_OF_WAY) != WordKeys.NO_SOUNDS_OF_WAY)
                    {
                        sounds.Write(block, WordKeys.SOUND, NewPlaces.SOUNDS);
                    }

                    break;
                case Classes.WHEEL:
                    NewWheels.WriteWheel(block);
                    break;
                case Classes.WALL when block.HasFlag(FlagBits.WALL_IS_SWITCHED_OFTEN):
                    numbers.Bits(EntityPlaces.FLAGS, FlagBits.WALL_IS_SWITCHED, true);
                    break;
                case Classes.FOG:
                case Classes.PARTICLES:
                case Classes.SPEW:
                    NewSparks.Write(block);
                    break;
                case Classes.ZONE:
                    numbers.Number(EntityPlaces.WAIT, block.Number(WordKeys.WAIT, ZONE_RESTS));
                    break;
                case Classes.ZONE_FOR_ONCE:
                    numbers.Number(EntityPlaces.WAIT, FOR_GOOD);
                    break;
                case Classes.ZONE_WITH_LINE:
                    numbers.Number(EntityPlaces.WAIT, block.Number(WordKeys.WAIT, LINE_RESTS));
                    WriteHeading(block);
                    break;
                case Classes.ZONE_THAT_PUSHES:
                    numbers.Number(EntityPlaces.OWN_SPEED, block.Number(WordKeys.SPEED, PUSHES));
                    WriteHeading(block);
                    break;
                case Classes.EXIT:
                    WriteHeading(block);
                    break;
                case Classes.CORNER when !block.Has(WordKeys.TARGET):
                    // Who comes to the end of his way stays there.
                    numbers.Number(EntityPlaces.WAIT, FOR_GOOD);
                    break;
                case Classes.SPEAKER when block.Has(WordKeys.SOUND):
                    WriteSpeaker(block);
                    break;
                case Classes.WAITING_USE:
                    WriteWaitingUse(block);
                    break;
            }
        }

        private static void WriteHeading(NewBlock block) =>
            block.Numbers.Three(EntityPlaces.HEADING, Heading.Of(block.Number(WordKeys.ANGLE)));

        private void WriteSpeaker(NewBlock block)
        {
            Draft numbers = block.Numbers;
            numbers.Whole(NewPlaces.SPEAKER_SOUND, sounds.NumberOf(block.Text(WordKeys.SOUND)));
            float loudness = numbers.NumberAt(EntityPlaces.LOUDNESS);
            if (!(loudness > 0f && loudness <= FULL_LOUDNESS))
            {
                numbers.Number(EntityPlaces.LOUDNESS, USUAL_LOUDNESS);
            }

            float lost = numbers.NumberAt(EntityPlaces.GETS_LOST);
            if (lost == 0f)
            {
                numbers.Number(EntityPlaces.GETS_LOST, USUALLY_LOST);
            }
            else if (lost == NEVER_LOST)
            {
                numbers.Number(EntityPlaces.GETS_LOST, 0f);
            }
        }

        // It is known whether the leader has used what makes it wait, but not who else it was: then it is the world.
        private void WriteWaitingUse(NewBlock block)
        {
            bool isOfLeader = level.Leader != null && block.Entity.Mover != null && block.Entity.Mover.IsOn;
            block.Numbers.Whole(EntityPlaces.SET_OFF_BY, isOfLeader ? level.Leader.Number : SaveContents.WORLD);
        }
    }
}
