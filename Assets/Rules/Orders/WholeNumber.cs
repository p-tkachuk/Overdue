namespace Overdue.Orders
{
    /// <summary>Cuts a number to a whole one, whatever a dialog has worked out.</summary>
    internal static class WholeNumber
    {
        public static int Of(double number)
        {
            if (double.IsNaN(number))
            {
                return 0;
            }

            if (number >= int.MaxValue)
            {
                return int.MaxValue;
            }

            return number <= int.MinValue ? int.MinValue : (int)number;
        }
    }
}
