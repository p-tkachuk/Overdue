using Overdue.Levels;
using UnityEngine;

namespace Overdue.Unity.Levels
{
    /// <summary>A thing of the level that is a square of one colour.</summary>
    internal sealed class Square : MadeThing
    {
        /// <param name="parent">Where Unity has the level.</param>
        public Square(Entity thing, SquareForm form, ThingNumbers numbers, Transform parent)
            : base(thing, form.Drawing, form.Places, numbers, parent)
        {
        }

        protected override void Paint(PassRenderer renderer, int standing, Look look, float roll) =>
            renderer.Show(standing, look.SquareColor);
    }
}
