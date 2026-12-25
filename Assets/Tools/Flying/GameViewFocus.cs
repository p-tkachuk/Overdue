using UnityEngine;

namespace Overdue.Tools.Flying
{
    /// <summary>
    /// In the Unity Editor, gives the Game view back the focus that a long frame, such as one in which a map is made,
    /// can take from it. While the view does not have the focus, Unity's Input System switches the keyboard and the
    /// mouse off, so nothing would answer them until the view is clicked. Outside of the Editor it does nothing.
    /// </summary>
    internal sealed class GameViewFocus
    {
#if UNITY_EDITOR
        // The view, when it had the focus as this was made; else null.
        private readonly UnityEditor.EditorWindow view;
#endif

        /// <summary>Remembers the Game view if it has the focus now. To be made before the long frames.</summary>
        public GameViewFocus()
        {
#if UNITY_EDITOR
            view = Application.isFocused ? UnityEditor.EditorWindow.focusedWindow : null;
#endif
        }

        /// <summary>
        /// Focuses the view again if it has lost the focus since. To be called in each frame for as long as that may
        /// happen. If another program was put in front, that was the user's choice, and it stays.
        /// </summary>
        public void Hold()
        {
#if UNITY_EDITOR
            if (view != null && !Application.isFocused
                && UnityEditorInternal.InternalEditorUtility.isApplicationActive)
            {
                view.Focus();
            }
#endif
        }
    }
}
