using static Overdue.Dialogs.Written;

namespace Overdue.Dialogs
{
    /// <summary>
    /// Has a lift come down to a party that comes in at its lower end. The map has a thing to touch at each way in
    /// there that calls the lift, but at one of them it lies under the floor, so that the lift stays at the top.
    /// </summary>
    internal static class LiftPlaceMend
    {
        private const string FILE = "bricksc2";

        // The entry that runs as the map is entered, and the one that calls the lift down.
        private const int BANK = 8, ENTERED = 1, CALL = 2402;

        // It is 1 for a party that comes in at the top and rides down. The first entry has it ride, and sets it to 0.
        private const string RIDES = "bricksc2_playelevscript";

        public static void Apply(MendedFile file)
        {
            if (file.Is(FILE) && file.Has(BANK, CALL))
            {
                file.Change(BANK, ENTERED, one => IsRide(one)
                    ? new[] { If(Is(RIDES, Operator.Equal, 0), Gosub($"{BANK}:{CALL}")), one } : Just(one));
            }
        }

        private static bool IsRide(SwitchCommand command) =>
            command.Kind == CommandKind.If && command.Expression.Compares(RIDES, Operator.Equal, 1);
    }
}
