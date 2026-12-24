using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using NUnit.Framework;
using Overdue.Maps;
using Overdue.Tools.Flying;

namespace Overdue.Tests
{
    /// <summary>Flying through a map.</summary>
    public sealed class FlightTests
    {
        [Test]
        public void ItGoesWhereItLooksAndTurnsToTheRight()
        {
            var flight = new Flight(Vector3.Zero, 90f);

            flight.Move(1f, 0f, 0f, 10f);
            Near(flight.Place, new Vector3(0f, 10f, 0f));
            flight.Move(0f, 1f, 0f, 10f);
            Near(flight.Place, new Vector3(10f, 10f, 0f));

            flight.Turn(90f, -30f);
            flight.Move(1f, 0f, 0f, 10f);
            Near(flight.Place, new Vector3(18.6603f, 10f, -5f));
            Assert.That(flight.ToEye(90f).Angles, Is.EqualTo(new Vector3(30f, 0f, 0f)));
        }

        [Test]
        public void ItStaysWithoutAWayAndNeverTipsOver()
        {
            var flight = new Flight(Vector3.One, 0f);

            flight.Move(0f, 0f, 0f, 10f);
            flight.Turn(0f, 200f);

            Assert.That(flight.Place, Is.EqualTo(Vector3.One));
            Assert.That(flight.ToEye(90f).Angles.X, Is.EqualTo(-89f));
        }

        [Test]
        public void ItBeginsWhereThePlayerDoesOrInTheMiddle()
        {
            var start = new Dictionary<string, string>
            {
                ["classname"] = "info_player_start", ["origin"] = "  8 -16   32", ["angle"] = " 90",
            };

            Flight atStart = FlightStart.Of(new EmptyMapWith(start));

            Near(atStart.Place, new Vector3(8f, -16f, 56f));
            Assert.That(atStart.ToEye(90f).Angles.Y, Is.EqualTo(90f));
            Near(FlightStart.Of(new EmptyMapWith()).Place, new Vector3(0f, 50f, 0f));
        }

        private static void Near(Vector3 place, Vector3 expected) =>
            Assert.That(Vector3.Distance(place, expected), Is.LessThan(0.001f), $"{place}");

        private sealed class EmptyMapWith : IMap
        {
            public EmptyMapWith(params Dictionary<string, string>[] things)
            {
                Things = things;
            }

            public string Name => "room";

            public IReadOnlyList<IReadOnlyDictionary<string, string>> Things { get; }

            public string ThingsText => string.Empty;

            public IReadOnlyList<Body> Bodies { get; } =
                new[] { new Body(new Vector3(-10f, 0f, -10f), new Vector3(10f, 100f, 10f), new Solid[0]) };

            public IReadOnlyList<Face> Faces { get; } = new Face[0];

            public IReadOnlyList<FogBody> Fogs { get; } = new FogBody[0];

            public ILightmaps Light() => throw new System.NotSupportedException();

            public ISight Sight() => throw new System.NotSupportedException();

            public Vector3 LightAt(Vector3 place, Lights lights) => Vector3.Zero;
        }
    }
}
