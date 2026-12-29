namespace Overdue.Saves
{
    /// <summary>Writes the speeds of new trains and of bodies that turn. Both stand still here.</summary>
    internal static class NewWheels
    {
        private const float USUAL_SPEED = 100f;
        private const int HARM_OF_TRAIN = 100;
        private const int HARM_OF_WHEEL = 2;

        /// <param name="block">Has all that its words say.</param>
        public static void WriteTrain(NewBlock block)
        {
            Draft numbers = block.Numbers;
            float speed = block.Number(WordKeys.SPEED, USUAL_SPEED);
            numbers.Number(EntityPlaces.OWN_SPEED, speed);
            numbers.Number(NewPlaces.SPEED_BEFORE, speed);
            numbers.Number(EntityPlaces.SPEED, speed);
            numbers.Number(EntityPlaces.SLOWS_BY, speed);
            numbers.Whole(
                NewPlaces.HARM,
                block.HasFlag(FlagBits.TRAIN_DOES_NO_HARM) ? 0 : block.Whole(WordKeys.HARM, HARM_OF_TRAIN));

            // It has come to the end of its way. Whether it was sent on since is written with the rest of what it does.
            numbers.Bits(EntityPlaces.FLAGS, FlagBits.TRAIN_IS_SET_GOING, false);
        }

        /// <param name="block">Has all that its words say.</param>
        public static void WriteWheel(NewBlock block)
        {
            block.Numbers.Number(EntityPlaces.OWN_SPEED, block.Number(WordKeys.SPEED, USUAL_SPEED));
            block.Numbers.Whole(NewPlaces.HARM, block.Whole(WordKeys.HARM, HARM_OF_WHEEL));
            block.Numbers.Bits(
                NewPlaces.KIND_BITS, EntityBits.FIRST_OF_WHEEL, block.HasFlag(FlagBits.WHEEL_HAS_FIRST_BIT));
            block.Numbers.Bits(
                NewPlaces.KIND_BITS, EntityBits.SECOND_OF_WHEEL, block.HasFlag(FlagBits.WHEEL_HAS_SECOND_BIT));
            block.Numbers.Three(
                EntityPlaces.HEADING,
                DrawnWay.AxisOf(block.Flags, FlagBits.WHEEL_TURNS_BY_ROLL, FlagBits.WHEEL_TURNS_BY_PITCH));
        }
    }
}
