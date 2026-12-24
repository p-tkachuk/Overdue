using UnityEngine;
using UnityEngine.InputSystem;

namespace Overdue.Tools
{
    /// <summary>
    /// The frame rate in a corner, which Shift with the backquote shows or hides. In the Editor and in development
    /// builds only: anywhere else it takes itself away.
    /// </summary>
    public sealed class FrameRateDisplay : MonoBehaviour
    {
        // How long the frames are counted for each figure shown.
        private const float SAMPLE_SECONDS = 0.5f;

        private bool isShown;
        private int frames;
        private float elapsed;
        private float slowest;
        private string text = string.Empty;
        private GUIStyle style;

        private void Awake()
        {
            if (!Debug.isDebugBuild)
            {
                Destroy(this);
            }
        }

        private void Update()
        {
            Keyboard keyboard = Keyboard.current;
            if (keyboard != null && keyboard.backquoteKey.wasPressedThisFrame && keyboard.shiftKey.isPressed)
            {
                isShown = !isShown;
                frames = 0;
                elapsed = 0f;
                slowest = 0f;
                text = string.Empty;
            }

            if (!isShown)
            {
                return;
            }

            float step = Time.unscaledDeltaTime;
            frames++;
            elapsed += step;
            slowest = Mathf.Max(slowest, step);
            if (elapsed >= SAMPLE_SECONDS)
            {
                string sync = QualitySettings.vSyncCount > 0 ? "vsync" : "no vsync";
                text = $"{frames / elapsed:0} FPS  {elapsed * 1000f / frames:0.0} ms (slowest {slowest * 1000f:0.0})  {sync}";
                frames = 0;
                elapsed = 0f;
                slowest = 0f;
            }
        }

        private void OnGUI()
        {
            if (!isShown || text.Length == 0)
            {
                return;
            }

            style ??= new GUIStyle(GUI.skin.label) { fontSize = 14, alignment = TextAnchor.UpperRight };
            var area = new Rect(0f, 4f, Screen.width - 8f, 24f);
            GUI.depth = -1000;
            style.normal.textColor = Color.black;
            GUI.Label(new Rect(area.x + 1f, area.y + 1f, area.width, area.height), text, style);
            style.normal.textColor = Color.yellow;
            GUI.Label(area, text, style);
        }
    }
}
