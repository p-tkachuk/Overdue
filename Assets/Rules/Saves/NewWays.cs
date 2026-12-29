using Overdue.Levels;

namespace Overdue.Saves
{
    /// <summary>
    /// Writes the ways of new doors, buttons and lifts: both ends, how fast they go, and what belongs together. All are
    /// at home here.
    /// </summary>
    internal sealed class NewWays
    {
        // How long a door or a button stays away when its word says nothing, in seconds.
        private const float STAYS_AWAY = 3f;

        private const int USUAL_HARM = 2;

        // A lift has this where all others have their speed.
        private const float LIFT_NUMBER = 5f;
        private const double PARTS_OF_LIFT_NUMBER = 10;

        private readonly Level level;
        private readonly NewSounds sounds;
        private readonly DoorTeams teams;

        public NewWays(Level level, NewSounds sounds)
        {
            this.level = level;
            this.sounds = sounds;
            teams = new DoorTeams(level);
        }

        /// <param name="block">Of one of these, or of the zone of a lift. It has all that its words say.</param>
        public void Write(NewBlock block)
        {
            int number = block.Entity.Number;
            if (block.Class == Classes.LIFT_ZONE)
            {
                WriteOther(block, number - 1, Classes.LIFT);
                return;
            }

            DrawnWay way = DrawnWay.Of(block.Entity, block.Class);
            WriteEnds(block, way);
            block.Numbers.Whole(EntityPlaces.STAGE, SavedNames.NumberOf(Stage.Home));
            if (block.Class == Classes.LIFT)
            {
                float faster = OfLift(block, WordKeys.GETS_FASTER_BY);
                float slower = OfLift(block, WordKeys.SLOWS_BY);
                WriteSpeeds(block.Numbers, (way.Speed, faster, slower), (way.Speed, faster, slower));
                WriteOther(block, number + 1, Classes.LIFT_ZONE);
                WriteHarm(block);
                sounds.Write(block, WordKeys.SOUND, NewPlaces.SOUNDS);
            }
            else
            {
                block.Numbers.Number(EntityPlaces.WAIT, block.Number(WordKeys.WAIT, STAYS_AWAY));
                if (block.Class == Classes.BUTTON)
                {
                    (float, float, float) own = OwnSpeeds(block, way);
                    WriteSpeeds(block.Numbers, own, own);
                    block.Numbers.Bits(NewPlaces.KIND_BITS, EntityBits.IS_BUTTON, true);
                }
                else
                {
                    WriteDoor(block, way);
                }
            }

            block.Numbers.Number(NewPlaces.WAIT_AWAY, block.Numbers.NumberAt(EntityPlaces.WAIT));
        }

        private static void WriteEnds(NewBlock block, DrawnWay way)
        {
            Draft numbers = block.Numbers;
            numbers.Three(NewPlaces.DRAWN_FIRST_END, way.First);
            numbers.Three(NewPlaces.DRAWN_SECOND_END, way.Second);
            numbers.Three(EntityPlaces.HEADING, way.Heading);
            if (block.Class == Classes.TURNING_DOOR)
            {
                // It stays where it is, and its ends are angles.
                numbers.Three(EntityPlaces.FIRST_END, block.Entity.Words.Three(WordKeys.PLACE));
                numbers.Three(EntityPlaces.SECOND_END, block.Entity.Words.Three(WordKeys.PLACE));
                numbers.Three(EntityPlaces.HOME_ANGLES, way.First);
                numbers.Three(EntityPlaces.AWAY_ANGLES, way.Second);
            }
            else
            {
                numbers.Three(EntityPlaces.FIRST_END, way.First);
                numbers.Three(EntityPlaces.SECOND_END, way.Second);
            }
        }

        private void WriteDoor(NewBlock block, DrawnWay way)
        {
            Draft numbers = block.Numbers;
            numbers.Number(NewPlaces.LENGTH_OF_WAY, way.Length);
            WriteHarm(block);
            if (block.Whole(WordKeys.SOUNDS_OF_WAY) != WordKeys.NO_SOUNDS_OF_WAY)
            {
                sounds.Write(block, WordKeys.SOUND, NewPlaces.SOUNDS);
                sounds.Write(block, WordKeys.OTHER_SOUND, NewPlaces.OTHER_SOUNDS);
            }

            int number = block.Entity.Number;
            DoorTeam team = teams.Of(block.Entity);
            (float Speed, float Faster, float Slower) own = OwnSpeeds(block, way);
            WriteSpeeds(numbers, own, team == null ? own : InTeam(own, team.SpeedOf(way)));
            numbers.Whole(NewPlaces.FIRST_OF_TEAM, team == null ? number : team.First);
            if (team != null)
            {
                numbers.Whole(NewPlaces.NEXT_OF_TEAM, team.After(number));
                numbers.Bits(EntityPlaces.STATE_BITS, EntityBits.IS_NOT_FIRST_OF_TEAM, team.First != number);
            }
        }

        // The speed of a door or a button, how fast it gets up to it and how fast it comes to rest. Without a word
        // of their own the last two are the speed.
        private static (float Speed, float Faster, float Slower) OwnSpeeds(NewBlock block, DrawnWay way) => (
            way.Speed, (float)block.Number(WordKeys.GETS_FASTER_BY, way.Speed),
            (float)block.Number(WordKeys.SLOWS_BY, way.Speed));

        // A door of a team goes so that it arrives with the others. What was the same as its speed stays the same
        // as that, and what was not changes by as much as the speed does.
        private static (float Speed, float Faster, float Slower) InTeam(
            (float Speed, float Faster, float Slower) own, float speed)
        {
            float times = speed / own.Speed;
            return (
                speed, own.Faster == own.Speed ? speed : times * own.Faster,
                own.Slower == own.Speed ? speed : times * own.Slower);
        }

        // A lift has such a word in tenths, as it has its speed.
        private static float OfLift(NewBlock block, string key)
        {
            double number = block.Number(key);
            return number == 0 ? LIFT_NUMBER : (float)(number / PARTS_OF_LIFT_NUMBER);
        }

        /// <param name="own">What it goes by itself, with how fast it gets there and comes to rest.</param>
        /// <param name="onWay">The same on its way, which is something else in a team of doors.</param>
        private static void WriteSpeeds(
            Draft numbers, (float Speed, float Faster, float Slower) own,
            (float Speed, float Faster, float Slower) onWay)
        {
            numbers.Number(EntityPlaces.OWN_SPEED, own.Speed);
            numbers.Number(NewPlaces.SECOND_SPEED, own.Faster);
            numbers.Number(NewPlaces.THIRD_SPEED, own.Slower);
            numbers.Number(NewPlaces.SPEED_BEFORE, onWay.Faster);
            numbers.Number(EntityPlaces.SPEED, onWay.Speed);
            numbers.Number(EntityPlaces.SLOWS_BY, onWay.Slower);
        }

        private static void WriteHarm(NewBlock block) =>
            block.Numbers.Whole(NewPlaces.HARM, block.Whole(WordKeys.HARM, USUAL_HARM));

        // A lift and its zone name each other. The zone has the next number.
        private void WriteOther(NewBlock block, int number, string name)
        {
            if (level.Find(number) is Entity other && Classes.Of(other) == name)
            {
                block.Numbers.Whole(NewPlaces.LIFT_OR_ZONE, number);
            }
        }
    }
}
