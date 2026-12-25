using UnityEngine;

namespace Overdue.Unity.Sounds
{
    /// <summary>Makes and lets go of Unity's objects that belong to no scene and are never saved.</summary>
    internal static class Hidden
    {
        public static GameObject Make(string name) => Hide(new GameObject(name));

        public static T Hide<T>(T thing)
            where T : Object
        {
            thing.hideFlags = HideFlags.HideAndDontSave;
            return thing;
        }

        /// <summary>It is gone at once, also while nothing is played in the Editor. Null does no harm.</summary>
        public static void LetGo(Object thing)
        {
            if (thing != null)
            {
                Object.DestroyImmediate(thing);
            }
        }
    }
}
