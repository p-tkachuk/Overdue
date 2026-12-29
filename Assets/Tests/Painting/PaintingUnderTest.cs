using System;
using System.Numerics;
using Overdue.Chance;
using Overdue.Files;
using Overdue.Painting;
using Overdue.Pictures;
using Overdue.Settings;
using Overdue.Showing;
using Overdue.Timing;

namespace Overdue.Tests
{
    /// <summary>Makes what is tested. This is the only file of the tests that knows the names of the classes.</summary>
    internal static class PaintingUnderTest
    {
        public static IPainter Painter(IKept<Picture> pictures, Dice dice) => new Painter(pictures, dice);

        public static IControlBoard Board(
            IPainter painter, Pointer pointer, Clock clock, Action<Vector2> movePointer, Choices choices = null) =>
            new ControlBoard(painter, pointer, clock, movePointer, choices ?? new Choices());

        public static IPanels Panels(IPainter painter, Clock clock) => new Panels(painter, clock);
    }
}
