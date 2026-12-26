using System;
using System.Collections.Generic;
using System.Globalization;
using System.Numerics;
using Overdue.Asking;
using Overdue.Levels;
using Overdue.Models;

namespace Overdue.Orders
{
    /// <summary>The commands that change the lamp of the world.</summary>
    internal sealed class LampOrders
    {
        private const string COLOR = "rgb";
        private const string ANGLES = "angles";

        // Without an exponent, which nobody writes in a map.
        private const string NUMBER = "0.########";

        private readonly IModelLights lights;

        public LampOrders(IModelLights lights) => this.lights = lights;

        public void AddTo(OrderBook book)
        {
            book.Add("light_setambientcolor", SetColor);
            book.Add("light_setambientdir", SetDirection);
        }

        private static void SetColor(EnteredLevel level, ICall call) =>
            Put(level.Level, new Lamp(call.Three(0), level.Level.Lamp?.Direction ?? Vector3.Zero));

        // The line has the yaw before the pitch.
        private void SetDirection(EnteredLevel level, ICall call)
        {
            Vector3 turn = call.Three(0);
            Vector3 color = level.Level.Lamp?.Color ?? Vector3.One;
            Lamp turned = lights.LampOf(new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
            {
                [COLOR] = Write(color),
                [ANGLES] = Write(new Vector3(turn.Y, turn.X, turn.Z)),
            });
            Put(level.Level, new Lamp(color, turned.Direction));
        }

        // Whoever has another lamp than the world had until now was given it by a scene, and keeps it.
        private static void Put(Level level, Lamp lamp)
        {
            Lamp before = level.Lamp;
            level.Lamp = lamp;
            foreach (Entity who in level.Entities)
            {
                Lamp his = who.Look.Lighting.Lamp;
                if (who.Kind != null && who.Kind.HasLamp && (his == null || his == before))
                {
                    who.Look.GiveLamp(lamp);
                }
            }
        }

        private static string Write(Vector3 numbers) =>
            $"{Write(numbers.X)} {Write(numbers.Y)} {Write(numbers.Z)}";

        private static string Write(float number) => number.ToString(NUMBER, CultureInfo.InvariantCulture);
    }
}
