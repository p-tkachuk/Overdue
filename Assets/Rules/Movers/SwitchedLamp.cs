using System.Collections.Generic;
using Overdue.Levels;
using Overdue.Maps;

namespace Overdue.Movers
{
    /// <summary>
    /// A lamp that can be switched. Several can share a style, and the last one that was used says how that is.
    /// </summary>
    internal sealed class SwitchedLamp : Thing
    {
        private const string STYLE = "style";
        private const int IS_OUT_AT_FIRST = 1;

        private readonly ISet<int> stylesThatAreOut;
        private readonly int style;

        public SwitchedLamp(Entity entity, Surroundings around)
            : base(entity)
        {
            stylesThatAreOut = around.Level.Lights.Out;
            style = StyleOf(entity);
        }

        /// <summary>Most lights always shine, or flicker by themselves.</summary>
        public static bool CanBeSwitched(Entity light) => StyleOf(light) >= Lights.FIRST_SWITCHED;

        public override void Enter() =>
            Entity.Mover ??= new Motion { IsOn = !Wording.HasFlag(Entity, IS_OUT_AT_FIRST) };

        public override void Use(Entity user)
        {
            Entity.Mover.IsOn = !Entity.Mover.IsOn;
            if (Entity.Mover.IsOn)
            {
                stylesThatAreOut.Remove(style);
            }
            else
            {
                stylesThatAreOut.Add(style);
            }
        }

        private static int StyleOf(Entity light) => (int)Wording.NumberOf(light, STYLE);
    }
}
