using System;
using System.Collections.Generic;
using System.Numerics;
using Overdue.Asking;
using Overdue.Basics;
using Overdue.Levels;
using Overdue.Models;

namespace Overdue.Orders
{
    /// <summary>The command that writes a word of somebody, and does at once what some of the words are for.</summary>
    internal sealed class WordOrders
    {
        private const float COVERS = 1f;

        // By the key: what to do with somebody and the word's new value.
        private readonly Dictionary<string, Action<Entity, string>> effects =
            new Dictionary<string, Action<Entity, string>>(StringComparer.OrdinalIgnoreCase)
            {
                ["default_anim"] = (who, value) => who.Animation.TakeAsOwn(value),
                ["alpha"] = (who, value) => SeeThrough(who.Look, One(value)),
                ["rgb"] = (who, value) => who.Look.LightByColor(Three(value)),
                ["r"] = (who, value) => ChangeColor(who.Look, color => new Vector3(One(value), color.Y, color.Z)),
                ["g"] = (who, value) => ChangeColor(who.Look, color => new Vector3(color.X, One(value), color.Z)),
                ["b"] = (who, value) => ChangeColor(who.Look, color => new Vector3(color.X, color.Y, One(value))),
                ["scale"] = (who, value) => who.Look.Scale = Three(value),
                [EntityWords.SCALING] = (who, value) => who.Look.ScalesWhole |= One(value) != 0f,
            };

        public void AddTo(OrderBook book) => book.AddForSomebody("entkey", Write);

        private void Write(EnteredLevel level, Entity who, ICall call)
        {
            string key = call.Text(1);
            string value = call.Text(2);
            if (key.Length == 0)
            {
                return;
            }

            who.SetWord(key, value);
            if (effects.TryGetValue(key, out Action<Entity, string> effect))
            {
                effect(who, value);
            }
        }

        private static void SeeThrough(Look look, float alpha)
        {
            look.Alpha = alpha;
            look.Blend = alpha == COVERS ? Blend.Covers : Blend.Adds;
        }

        private static void ChangeColor(Look look, Func<Vector3, Vector3> change) =>
            look.GiveColor(change(look.Lighting.Color));

        private static float One(string value) => (float)LeadingNumber.Of(value);

        private static Vector3 Three(string value)
        {
            string[] numbers = value.Split((char[])null, StringSplitOptions.RemoveEmptyEntries);
            return new Vector3(At(numbers, 0), At(numbers, 1), At(numbers, 2));
        }

        private static float At(string[] numbers, int index) => index < numbers.Length ? One(numbers[index]) : 0f;
    }
}
