using Overdue.Levels;
using Overdue.Maps;

namespace Overdue.Saves
{
    /// <summary>
    /// Writes for a new block of one without a kind how it moves, and what happens to it: when something is in its way,
    /// when it is touched, when it is used, and what it does next by itself.
    /// </summary>
    internal sealed class NewDeeds
    {
        private readonly Level level;
        private readonly Deeds deeds;

        /// <param name="deeds">Those of the save that is written.</param>
        public NewDeeds(Level level, Deeds deeds)
        {
            this.level = level;
            this.deeds = deeds;
        }

        public void Write(NewBlock block)
        {
            Draft numbers = block.Numbers;
            numbers.Whole(NewPlaces.MOVES, MoveOf(block.Class));
            numbers.Whole(NewPlaces.STOPPED_BY, StoppedBy(block.Class));
            numbers.Whole(NewPlaces.DEED_WHEN_STOPPED, WhenStopped(block.Class));
            numbers.Whole(NewPlaces.DEED_WHEN_TOUCHED, WhenTouched(block));
            numbers.Whole(EntityPlaces.DEED_WHEN_USED, WhenUsed(block));
            (int deed, long tick) = Next(block);
            numbers.Whole(EntityPlaces.NEXT_DEED, deed);
            numbers.Number(EntityPlaces.NEXT, SavedTime.Of(tick));
        }

        private static int MoveOf(string name) => name switch
        {
            Classes.DOOR => SavedMoves.AS_BODY,
            Classes.TURNING_DOOR => SavedMoves.AS_BODY,
            Classes.BUTTON => SavedMoves.AS_BUTTON,
            Classes.LIFT => SavedMoves.AS_BODY,
            Classes.TRAIN => SavedMoves.AS_BODY,
            Classes.WHEEL => SavedMoves.AS_BODY,
            Classes.COMPANION => SavedMoves.AS_BODY,
            _ => SavedMoves.NOT,
        };

        private static int StoppedBy(string name) => name switch
        {
            Classes.BUTTON => SavedMoves.AS_PEOPLE,
            Classes.PARTICLES => SavedMoves.AS_SPARKS,
            Classes.SPEW => SavedMoves.AS_SPARKS,
            _ => SavedMoves.BY_NOTHING,
        };

        private int WhenStopped(string name) => name switch
        {
            Classes.DOOR => Deeds.DOOR_IS_STOPPED,
            Classes.TURNING_DOOR => Deeds.DOOR_IS_STOPPED,
            Classes.LIFT => Deeds.LIFT_IS_STOPPED,
            Classes.TRAIN => Deeds.TRAIN_IS_STOPPED,
            Classes.WHEEL => Deeds.WHEEL_IS_STOPPED,
            _ => deeds.None,
        };

        private int WhenTouched(NewBlock block)
        {
            switch (block.Class)
            {
                case Classes.DOOR:
                case Classes.TURNING_DOOR:
                    // It says what it has to say to who runs into it.
                    return block.Has(WordKeys.NAME) && block.Has(WordKeys.MESSAGE) ? Deeds.DOOR_IS_TOUCHED : deeds.None;
                case Classes.BUTTON:
                    return block.Has(WordKeys.NAME) ? deeds.None : Deeds.BUTTON_IS_TOUCHED;
                case Classes.LIFT_ZONE:
                    return Deeds.LIFT_ZONE_IS_TOUCHED;
                case Classes.ZONE:
                case Classes.ZONE_FOR_ONCE:
                    return Deeds.ZONE_IS_TOUCHED;
                case Classes.ZONE_WITH_LINE:
                    return Deeds.LINE_IS_TOUCHED;
                case Classes.EXIT:
                    return Deeds.EXIT_IS_TOUCHED;
                case Classes.ZONE_THAT_PUSHES:
                    return Deeds.PUSH_IS_TOUCHED;
                case Classes.CORNER:
                    return deeds.CornerIsTouched;
                default:
                    return deeds.None;
            }
        }

        private int WhenUsed(NewBlock block)
        {
            bool isOff = block.Entity.Stops == Stops.Nothing;
            switch (block.Class)
            {
                case Classes.DOOR:
                case Classes.TURNING_DOOR:
                    return Deeds.DOOR_IS_USED;
                case Classes.BUTTON:
                    return Deeds.BUTTON_IS_USED;
                case Classes.LIFT:
                    return Deeds.LIFT_IS_USED;
                case Classes.TRAIN:
                    return Deeds.TRAIN_IS_USED;
                case Classes.WHEEL:
                    return Deeds.WHEEL_IS_USED;
                case Classes.WALL:
                    bool isGone = isOff && !block.HasFlag(FlagBits.WALL_CAN_COME_BACK | FlagBits.WALL_STAYS_USED);
                    return isGone ? deeds.None : Deeds.WALL_IS_USED;
                case Classes.PARTICLES:
                    return Deeds.PARTICLES_ARE_USED;
                case Classes.SPEW:
                    return Deeds.SPEW_IS_USED;
                case Classes.PASSAGE:
                    return Deeds.PASSAGE_IS_USED;
                case Classes.ZONE:
                case Classes.ZONE_FOR_ONCE:
                    return isOff ? Deeds.ZONE_IS_SWITCHED_ON : deeds.GoesOff;
                case Classes.RELAY:
                    return Deeds.RELAY_IS_USED;
                case Classes.SPEAKER:
                    return block.Has(WordKeys.SOUND) ? Deeds.SPEAKER_IS_USED : deeds.None;
                case Classes.LAMP:
                    return block.Whole(WordKeys.STYLE) >= Lights.FIRST_SWITCHED ? Deeds.LAMP_IS_USED : deeds.None;
                default:
                    return deeds.None;
            }
        }

        // What it does next, and in which tick; 0 for never.
        private (int Deed, long Tick) Next(NewBlock block)
        {
            long nextTick = level.Ticks + 1;
            switch (block.Class)
            {
                case Classes.DOOR:
                case Classes.TURNING_DOOR:
                    return (Deeds.DOOR_BEGINS, 0);
                case Classes.COMPANION:
                    return (Deeds.COMPANION_BEGINS, nextTick);
                case Classes.CALL_BUTTON:
                    return (Deeds.CALL_BUTTON_BEGINS, nextTick);
                case Classes.WAITING_USE:
                    return (deeds.UseComes, block.Entity.Mover?.Due ?? 0);
                case Classes.SPEAKER when block.Has(WordKeys.SOUND) && block.Number(WordKeys.WAIT) != 0:
                    return (deeds.SoundIsHeard, block.HasFlag(FlagBits.SPEAKER_IS_ON) ? nextTick : 0);
                default:
                    return (deeds.None, 0);
            }
        }
    }
}
