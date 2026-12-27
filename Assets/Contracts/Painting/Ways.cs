namespace Overdue.Painting
{
    /// <summary>
    /// To which controls some keys lead from one. Each is null for none. Set by whoever shows the controls; asked by
    /// <see cref="IControlBoard.Walk"/>. A way may lead to a control that the player cannot use just now, such as a dim
    /// one: then the walk goes on from there in the same direction.
    /// </summary>
    public sealed class Ways
    {
        /// <summary>By Tab.</summary>
        public Control Next { get; set; }

        /// <summary>By Tab with Shift.</summary>
        public Control Before { get; set; }

        public Control Left { get; set; }

        public Control Right { get; set; }

        public Control Up { get; set; }

        public Control Down { get; set; }
    }
}
