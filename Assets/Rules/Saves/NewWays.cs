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
                WriteSpeeds(block.Numbers, way.Speed, LIFT_NUMBER, way.Speed, LIFT_NUMBER);
                WriteOther(block, number + 1, Classes.LIFT_ZONE);
                WriteHarm(block);
                sounds.Write(block, WordKeys.SOUND, NewPlaces.SOUNDS);
            }
            else
            {
                block.Numbers.Number(EntityPlaces.WAIT, block.Number(WordKeys.WAIT, STAYS_AWAY));
                if (block.Class == Classes.BUTTON)
                {
                    WriteSpeeds(block.Numbers, way.Speed, way.Speed, way.Speed, way.Speed);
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
            sounds.Write(block, WordKeys.SOUND, NewPlaces.SOUNDS);
            sounds.Write(block, WordKeys.OTHER_SOUND, NewPlaces.OTHER_SOUNDS);

            int number = block.Entity.Number;
            DoorTeam team = teams.Of(block.Entity);
            float speed = team == null ? way.Speed : team.SpeedOf(way);
            WriteSpeeds(numbers, way.Speed, way.Speed, speed, speed);
            numbers.Whole(NewPlaces.FIRST_OF_TEAM, team == null ? number : team.First);
            if (team != null)
            {
                numbers.Whole(NewPlaces.NEXT_OF_TEAM, team.After(number));
                numbers.Bits(EntityPlaces.STATE_BITS, EntityBits.IS_NOT_FIRST_OF_TEAM, team.First != number);
            }
        }

        /// <param name="own">What it goes by itself.</param>
        /// <param name="behindOwn">What stands in the two places behind that.</param>
        /// <param name="speed">What it goes on its way.</param>
        /// <param name="aroundSpeed">What stands before and behind that.</param>
        private static void WriteSpeeds(Draft numbers, float own, float behindOwn, float speed, float aroundSpeed)
        {
            numbers.Number(EntityPlaces.OWN_SPEED, own);
            numbers.Number(NewPlaces.SECOND_SPEED, behindOwn);
            numbers.Number(NewPlaces.THIRD_SPEED, behindOwn);
            numbers.Number(NewPlaces.SPEED_BEFORE, aroundSpeed);
            numbers.Number(EntityPlaces.SPEED, speed);
            numbers.Number(EntityPlaces.SLOWS_BY, aroundSpeed);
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
