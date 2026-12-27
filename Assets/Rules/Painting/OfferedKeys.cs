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
            key == "MWHEELUP" || key == "MWHEELDOWN" || key == "HOME" || key == "END";
    }
}
