using System;
using Overdue.Settings;
using UnityEngine;

namespace Overdue.App
{
    /// <summary>
    /// Has the window fill the screen or not, as the player's settings say. As long as nothing was ever chosen there it
    /// stays as it is, and so it does when he turns it by the system's own keys, until the settings change.
    /// </summary>
    public sealed class WindowFill
    {
        /// <summary>The setting: 0 for a window, 1 for the whole screen, and below 0 for neither.</summary>
        public const string SETTING = "vid_fullscreen";

        // How much of the screen a window takes, each way.
        private const float SHARE_OF_WINDOW = 0.75f;

        private readonly ISettings settings;
        private readonly Action<bool> fill;

        private int changes = -1;
        private float carriedOut = -1f;

        /// <param name="fill">Fills the screen, or makes it a window.</param>
        public WindowFill(ISettings settings, Action<bool> fill)
        {
            this.settings = settings;
            this.fill = fill;
        }

        /// <summary>Carries out the setting when it has changed. Asked in every frame.</summary>
        public void Follow()
        {
            if (settings.Changes == changes)
            {
                return;
            }

            changes = settings.Changes;
            float wanted = settings.Text(SETTING).Length > 0 ? settings.Number(SETTING) : carriedOut;
            if (wanted >= 0f && wanted != carriedOut)
            {
                carriedOut = wanted;
                fill(wanted != 0f);
            }
        }

        /// <summary>
        /// Fills the screen that the window is on with as many pixels as it has, or makes it a window in the screen's
        /// shape. The Editor's own window is left alone.
        /// </summary>
        public static void Fill(bool isFull)
        {
            if (Application.isEditor || Screen.fullScreen == isFull)
            {
                return;
            }

            DisplayInfo screen = Screen.mainWindowDisplayInfo;
            float share = isFull ? 1f : SHARE_OF_WINDOW;
            Screen.SetResolution(
                Mathf.RoundToInt(screen.width * share), Mathf.RoundToInt(screen.height * share),
                isFull ? FullScreenMode.FullScreenWindow : FullScreenMode.Windowed);
        }
    }
}
