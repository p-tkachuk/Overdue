using System.Numerics;
using Overdue.Levels;
using Overdue.Maps;

namespace Overdue.Saves
{
    /// <summary>What the things of a level do that move by themselves or are switched.</summary>
    internal sealed class MoverMaker
    {
        // For FLAGS: a lamp that is out at first, and a speaker that is heard all the time and is on, or is off.
        private const int LAMP_IS_OUT = 0x1;
        private const int SPEAKER_IS_ON = 0x1;
        private const int SPEAKER_IS_OFF = 0x2;

        // By the number for them.
        private static readonly Stage[] STAGES = { Stage.Away, Stage.Home, Stage.Leaving, Stage.Returning };

        private readonly TrainMaker trains;

        /// <param name="level">All its entities are there.</param>
        public MoverMaker(Level level)
        {
            trains = new TrainMaker(level);
        }

        /// <summary>Null for all that need none.</summary>
        public Motion Make(Entity entity, in SavedEntity saved)
        {
            switch (Classes.Of(entity))
            {
                case Classes.DOOR:
                case Classes.BUTTON:
                    return ToAndFro(saved);
                case Classes.TURNING_DOOR:
                    Motion door = ToAndFro(saved);
                    door.AwayAngles = saved.Three(EntityPlaces.AWAY_ANGLES);
                    return door;
                case Classes.LIFT:
                    Motion lift = ToAndFro(saved);
                    bool isOnWay = lift.Stage == Stage.Leaving || lift.Stage == Stage.Returning;
                    lift.Step = isOnWay ? saved.Numbers.Number(EntityPlaces.STEP) : 0f;
                    return lift;
                case Classes.WHEEL:
                    return new Motion { IsOn = saved.Three(EntityPlaces.TURNING) != Vector3.Zero };
                case Classes.ZONE:
                    return new Motion { Due = saved.Next };
                case Classes.ZONE_WITH_LINE:
                    return new Motion { Due = saved.Next, HasFired = saved.Next != 0 };
                case Classes.WAITING_USE:
                    return new Motion { Due = saved.Next, IsOn = true };
                case Classes.LAMP:
                    return Words.Whole(entity.Words.Find(WordKeys.STYLE)) >= Lights.FIRST_SWITCHED
                        ? new Motion { IsOn = !saved.Has(EntityPlaces.FLAGS, LAMP_IS_OUT) } : null;
                case Classes.SPEAKER:
                    return saved.Has(EntityPlaces.FLAGS, SPEAKER_IS_ON | SPEAKER_IS_OFF)
                        ? new Motion { IsOn = saved.Has(EntityPlaces.FLAGS, SPEAKER_IS_ON) } : null;
                case Classes.TRAIN:
                    return trains.Make(saved);
                default:
                    return null;
            }
        }

        private static Motion ToAndFro(in SavedEntity saved)
        {
            int number = saved.Numbers.Whole(EntityPlaces.STAGE);
            Stage stage = number >= 0 && number < STAGES.Length ? STAGES[number] : Stage.Home;

            // On its way the save has another time in the same place.
            return new Motion { Stage = stage, Due = stage == Stage.Away ? saved.Next : 0 };
        }
    }
}
