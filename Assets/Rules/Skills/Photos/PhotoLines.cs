namespace Overdue.Skills
{
    /// <summary>The lines of the console that the photo camera has, and that its keys send.</summary>
    internal static class PhotoLines
    {
        public const string TOGGLE = "photo_toggle";
        public const string ON = "photo_on";
        public const string OFF = "photo_off";
        public const string LEFT = "photo_left";
        public const string RIGHT = "photo_right";

        /// <summary>With the number of a place behind it, counted from 0.</summary>
        public const string GO_TO = "photo_gotoslot";

        public const string SNAPSHOT = "photo_snapshot";
        public const string DELETE = "photo_delete";
        public const string BEGIN_ZOOM_IN = "+photo_zoom_in";
        public const string BEGIN_ZOOM_OUT = "+photo_zoom_out";
        public const string END_ZOOM_IN = "-photo_zoom_in";
        public const string END_ZOOM_OUT = "-photo_zoom_out";
        public const string BEGIN_HELP = "+photo_help";
        public const string END_HELP = "-photo_help";
    }
}
