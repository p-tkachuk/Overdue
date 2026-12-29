namespace Overdue.Painting
{
    /// <summary>Which keys each kind of controls goes by. All others are free for the screen that shows them.</summary>
    internal static class OfferedKeys
    {
        /// <summary>Whether a control goes by a key, also when nothing comes of it just now.</summary>
        public static bool GoesBy(Control control, string key, HeldKeys held) => control switch
        {
            PushButton _ => key == "ENTER",
            EditField _ => key != "TAB" && (!Scrolls(key) || IsForField(key)),
            NumberSlider slider => SliderKeys.NumberAfter(slider, key, held).HasValue,
            PickList _ => Scrolls(key) || key == "ENTER",
            _ => Scrolls(key),
        };

        /// <summary>Whether it is the mouse's wheel, which counts as two keys.</summary>
        public static bool IsWheel(string key) => key == "MWHEELUP" || key == "MWHEELDOWN";

        private static bool Scrolls(string key)
        {
            switch (key)
            {
                case "UPARROW":
                case "DOWNARROW":
                case "MWHEELUP":
                case "MWHEELDOWN":
                case "PGUP":
                case "PGDN":
                case "KP_PGUP":
                case "KP_PGDN":
                case "HOME":
                case "END":
                    return true;
                default:
                    return false;
            }
        }

        // Of those that scroll. The others lead away from a field.
        private static bool IsForField(string key) =>
            IsWheel(key) || key == "HOME" || key == "END";
    }
}
