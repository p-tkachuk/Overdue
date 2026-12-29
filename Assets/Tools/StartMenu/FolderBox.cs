using System;
using System.Collections.Generic;
using Overdue.App;
using Overdue.Files;
using Overdue.Tools.Interface;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using static Overdue.Tools.Interface.Style;

namespace Overdue.Tools.StartMenu
{
    /// <summary>
    /// The question where the game is installed: a box to type or paste the folder into, a button for the system's
    /// dialog and one to check what is written, and a line that says how it stands.
    /// </summary>
    internal sealed class FolderBox
    {
        private const float HEIGHT = 50f;
        private const float CHECK_WIDTH = 120f;
        private const float BROWSE_WIDTH = 150f;
        private const float GAP = 12f;

        private const string FOUND = "Anachronox was found in this folder.";
        private const string TAKEN = "Anachronox is in this folder. The game is read from it.";
        // With the names of the programs.
        private const string DIFFERS =
            "Anachronox is in this folder, but this copy's {0} is of another version than the one this program was made " +
            "for. The game can be started; some of its texts and numbers may be wrong or missing.";
        private const string NOT_FOUND =
            "The Steam version of Anachronox was not found. Choose the game's folder with Browse, or write or paste " +
            "it (Ctrl+V) and press Check: the one holding anox.exe, or its anoxdata folder.";
        private const string EXAMPLE = @"C:\Program Files (x86)\Steam\steamapps\common\Anachronox";
        private const string UNCHECKED = "Not checked yet: press Check to look for the game in this folder.";

        private readonly GameFolder folder;
        private readonly Action checkedNow;
        private readonly InputField field;
        private readonly Image edge;
        private readonly Image statusDot;
        private readonly Text status;
        private readonly List<Selectable> controls = new List<Selectable>();

        /// <param name="checkedNow">Told when <see cref="IsReady"/> may have changed.</param>
        public FolderBox(
            StartControls kit, float left, float top, float width, GameFolder folder, Action checkedNow)
        {
            this.folder = folder;
            this.checkedNow = checkedNow;
            bool canBrowse = FolderPicker.IsAvailable;
            float fieldWidth = width - CHECK_WIDTH - GAP - (canBrowse ? BROWSE_WIDTH + GAP : 0f);

            edge = Shape("Folder Edge", kit.Card, LINE_STRONG, kit.Rounded);
            Place(edge.rectTransform, left, top, fieldWidth, HEIGHT);
            field = CreateField(kit);
            controls.Add(field);
            float x = left + fieldWidth + GAP;
            if (canBrowse)
            {
                controls.Add(kit.Secondary("Browse...", x, top, BROWSE_WIDTH, HEIGHT,
                    "Choose the game's folder in a dialog; the game is then read from it.", Browse));
                x += BROWSE_WIDTH + GAP;
            }

            controls.Add(kit.Secondary("Check", x, top, CHECK_WIDTH, HEIGHT,
                "Check that Anachronox is in the folder written in the box; if it is, the game is read from there.",
                Check));

            statusDot = Shape("Status Dot", kit.Card, CYAN, kit.Circle, 5f);
            Place(statusDot.rectTransform, left + 2f, top + 69f, 10f, 10f);
            status = kit.Label(kit.Card, string.Empty, 17, TEXT_MUTED);
            status.alignment = TextAnchor.UpperLeft;
            status.horizontalOverflow = HorizontalWrapMode.Wrap;
            Place(status.rectTransform, left + 22f, top + 64f, width - 22f, 44f);

            IsReady = folder.Data != null;
            field.SetTextWithoutNotify(folder.Data ?? string.Empty);
            if (IsReady)
            {
                SayFound(FOUND);
            }
            else
            {
                Say(NOT_FOUND, TEXT_MUTED, ERROR);
            }

            field.onValueChanged.AddListener(_ => TakeEdit());
        }

        /// <summary>The box and its buttons, from the left.</summary>
        public IReadOnlyList<Selectable> Controls => controls;

        /// <summary>Whether the game is in the folder that the box shows, and is read from there.</summary>
        public bool IsReady { get; private set; }

        private string Written => field.text.Trim().Trim('"');

        /// <summary>The box's edge lights while it has the keys. Asked once a frame.</summary>
        public void Light() => edge.color = field.isFocused ? CYAN : LINE_STRONG;

        private InputField CreateField(StartControls kit)
        {
            Image back = Shape("Folder", edge.transform, Color.white, kit.Rounded);
            Inset(back.rectTransform, 1f);
            Text typed = kit.Label(back.transform, string.Empty, 20, TEXT);
            Text placeholder =
                kit.Label(back.transform, EXAMPLE, 20, TEXT_FAINT, FontStyle.Italic);
            foreach (Text text in new[] { typed, placeholder })
            {
                UiKit.Stretch(text.rectTransform);
                text.rectTransform.offsetMin = new Vector2(16f, 0f);
                text.rectTransform.offsetMax = new Vector2(-16f, 0f);
            }

            var made = back.gameObject.AddComponent<InputField>();
            made.textComponent = typed;
            made.placeholder = placeholder;
            made.caretColor = CYAN;
            made.customCaretColor = true;
            made.caretWidth = 2;
            made.selectionColor = new Color(0f, 0.88f, 0.94f, 0.3f);
            made.lineType = InputField.LineType.SingleLine;
            Tint(made, back, FIELD, FIELD, FIELD, FIELD);
            made.onEndEdit.AddListener(_ =>
            {
                if (Keyboard.current != null && (Keyboard.current.enterKey.wasPressedThisFrame
                    || Keyboard.current.numpadEnterKey.wasPressedThisFrame))
                {
                    Check();
                }
            });
            kit.Help(made.gameObject,
                "The folder that holds anox.exe, or its anoxdata. Enter, or Check, looks for the game there.");
            return made;
        }

        // A folder written and not checked yet is not the one the game is read from.
        private void TakeEdit()
        {
            IsReady = folder.Data != null && field.text == folder.Data;
            if (IsReady)
            {
                SayFound(FOUND);
            }
            else
            {
                Say(UNCHECKED, TEXT_MUTED, TEXT_FAINT);
            }

            checkedNow();
        }

        private void Check()
        {
            string reason = GameInstall.WhyNoGame(Written);
            if (reason == null && !folder.Use(Written))
            {
                reason = "This folder can no longer be read.";
            }

            IsReady = reason == null;
            if (IsReady)
            {
                field.SetTextWithoutNotify(folder.Data);
                SayFound(TAKEN);
            }
            else
            {
                Say(reason, ERROR, ERROR);
            }

            checkedNow();
        }

        // The folder chosen in the system's dialog goes into the box and is checked.
        private void Browse()
        {
            string chosen = FolderPicker.Pick("Choose the folder where Anachronox is installed", Written);
            if (chosen != null)
            {
                field.SetTextWithoutNotify(chosen);
                Check();
            }
        }

        private void SayFound(string text)
        {
            IReadOnlyList<string> differing = folder.Differing();
            if (differing.Count == 0)
            {
                Say(text, TEXT_MUTED, CYAN);
            }
            else
            {
                Say(string.Format(DIFFERS, string.Join(", ", differing)), TEXT, ERROR);
            }
        }

        private void Say(string text, Color textColor, Color dotColor)
        {
            status.text = text;
            status.color = textColor;
            statusDot.color = dotColor;
        }
    }
}
