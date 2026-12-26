using System.Numerics;
using Overdue.Asking;
using Overdue.Levels;

namespace Overdue.Orders
{
    /// <summary>The commands that send somebody flying, and take from him what others run into.</summary>
    internal static class FlightOrders
    {
        public static void AddTo(AimBook book)
        {
            book.AddForSomebody("AI_SetVelocityXYZ", 4, Fly);
            book.AddForSomebody("AI_DeSolidify", 1, TakeBox);
        }

        private static void Fly(AimedLevel level, Entity who, ICall call)
        {
            if (Flights.CanFly(who))
            {
                Flights.Begin(who, call.Three(1));
            }
            else
            {
                level.Mistakes.Tell(call, "finds no flyer in", who.Kind?.Name ?? call.Word(0));
            }
        }

        private static void TakeBox(AimedLevel level, Entity who, ICall call)
        {
            who.Stops = Stops.Nothing;
            who.Lowest = Vector3.Zero;
            who.Highest = Vector3.Zero;
            Flights.End(who);
        }
    }
}
