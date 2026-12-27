namespace Overdue.Painting
{
    /// <summary>Knows which control has the keys, and tells a field to type in when it has lost them.</summary>
    internal sealed class KeyHolder
    {
        // Null for none.
        private Control holder;

        /// <summary>The control that has them; null for none.</summary>
        public Control Current
        {
            get
            {
                TakeFromHidden();
                return holder;
            }
        }

        public static bool CanHave(Control control) =>
            !control.NeverHasKeys && !control.IsHidden && !(control is ProgressBar);

        /// <summary>
        /// Gives them to a control, or to nobody for null and for one that cannot have them. A field that loses them is
        /// asked when they are there already. That can change everything.
        /// </summary>
        public void Give(Control control)
        {
            Control before = Current;
            holder = control != null && CanHave(control) ? control : null;
            if (before != holder && before is EditField field)
            {
                field.Finished?.Invoke();
            }
        }

        /// <summary>A hidden one loses them for good, and is not asked. To be called wherever it could be noticed.</summary>
        public void TakeFromHidden()
        {
            if (holder != null && holder.IsHidden)
            {
                holder = null;
            }
        }

        /// <summary>A control goes away. It is not asked.</summary>
        public void Forget(Control control) => holder = holder == control ? null : holder;
    }
}
