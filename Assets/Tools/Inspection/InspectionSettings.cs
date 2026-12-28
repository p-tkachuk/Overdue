using System;
using System.Collections.Generic;

namespace Overdue.Tools.Inspection
{
    /// <summary>
    /// What is to be shown and highlighted. It stays as it is while levels are entered one after another.
    /// </summary>
    internal sealed class InspectionSettings
    {
        private readonly HashSet<SceneCategory> shown = new HashSet<SceneCategory>();
        private readonly HashSet<SceneCategory> highlighted = new HashSet<SceneCategory>();
        private bool highlightsInteractive;

        public InspectionSettings()
        {
            foreach (SceneCategory category in Categories)
            {
                if (IsDrawnByGame(category))
                {
                    shown.Add(category);
                }
            }
        }

        /// <summary>Raised after any setting changes.</summary>
        public event Action Changed;

        /// <summary>The groups, in the order in which they are listed.</summary>
        public static IReadOnlyList<SceneCategory> Categories { get; } =
            (SceneCategory[])Enum.GetValues(typeof(SceneCategory));

        /// <summary>Whether everything that is probably interactive is highlighted, whatever its group.</summary>
        public bool HighlightsInteractive
        {
            get => highlightsInteractive;
            set
            {
                if (highlightsInteractive != value)
                {
                    highlightsInteractive = value;
                    Changed?.Invoke();
                }
            }
        }

        /// <summary>Whether the game itself draws what is in a group. Such a group is shown at first.</summary>
        public static bool IsDrawnByGame(SceneCategory category) => category <= SceneCategory.MapPart;

        public bool IsShown(SceneCategory category) => shown.Contains(category);

        public void SetShown(SceneCategory category, bool isShown) => Set(shown, category, isShown);

        public bool IsHighlighted(SceneCategory category) => highlighted.Contains(category);

        /// <summary>What is hidden is not highlighted, so this shows the group as well.</summary>
        public void SetHighlighted(SceneCategory category, bool isHighlighted)
        {
            if (isHighlighted)
            {
                SetShown(category, true);
            }

            Set(highlighted, category, isHighlighted);
        }

        /// <summary>Whether the item is to be highlighted. A hidden one never is.</summary>
        public bool IsHighlighted(SceneItem item) => IsShown(item.Category)
            && (IsHighlighted(item.Category) || (highlightsInteractive && item.IsProbablyInteractive));

        public void ShowAll()
        {
            foreach (SceneCategory category in Categories)
            {
                SetShown(category, true);
            }
        }

        /// <summary>Hides the groups that the game does not draw; the others stay as they are.</summary>
        public void HideUnseen()
        {
            foreach (SceneCategory category in Categories)
            {
                if (!IsDrawnByGame(category))
                {
                    SetShown(category, false);
                }
            }
        }

        /// <summary>Ends every highlight. What is shown stays as it is.</summary>
        public void ClearHighlights()
        {
            foreach (SceneCategory category in Categories)
            {
                SetHighlighted(category, false);
            }

            HighlightsInteractive = false;
        }

        private void Set(HashSet<SceneCategory> categories, SceneCategory category, bool isIn)
        {
            if (isIn ? categories.Add(category) : categories.Remove(category))
            {
                Changed?.Invoke();
            }
        }
    }
}
