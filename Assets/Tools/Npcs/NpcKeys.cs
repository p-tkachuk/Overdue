using System;
using UnityEngine.InputSystem;

namespace Overdue.Tools.Npcs
{
    /// <summary>The keys of the NPC viewer, for its lists, its search and what the guest plays.</summary>
    internal sealed class NpcKeys
    {
        private const int PAGE = 10;

        private readonly NpcViewerPanel panel;
        private readonly Rehearsal rehearsal;
        private readonly Action<int> stepGuest;
        private readonly Action<int> stepSequence;
        private readonly Action frame;

        /// <param name="stepGuest">Shows the one so many further down the list; 0 for the one there is.</param>
        /// <param name="stepSequence">The same for what the guest plays.</param>
        /// <param name="frame">Looks at the whole guest.</param>
        public NpcKeys(
            NpcViewerPanel panel, Rehearsal rehearsal, Action<int> stepGuest, Action<int> stepSequence, Action frame)
        {
            this.panel = panel;
            this.rehearsal = rehearsal;
            this.stepGuest = stepGuest;
            this.stepSequence = stepSequence;
            this.frame = frame;
        }

        /// <summary>One frame.</summary>
        public void Read(Keyboard keyboard)
        {
            if (panel.IsTyping)
            {
                ReadWhileTyping(keyboard);
            }
            else if (!ReadForLists(keyboard))
            {
                ReadForGuest(keyboard);
            }
        }

        private void ReadWhileTyping(Keyboard keyboard)
        {
            if (keyboard.escapeKey.wasPressedThisFrame)
            {
                panel.Search.text = string.Empty;
                panel.Search.DeactivateInputField();
            }
            else if (keyboard.downArrowKey.wasPressedThisFrame || keyboard.enterKey.wasPressedThisFrame)
            {
                // From the search into the list.
                panel.Search.DeactivateInputField();
                stepGuest(1);
            }
        }

        private bool ReadForLists(Keyboard keyboard)
        {
            if ((keyboard.ctrlKey.isPressed && keyboard.fKey.wasPressedThisFrame)
                || keyboard.slashKey.wasPressedThisFrame)
            {
                panel.Search.ActivateInputField();
                panel.Search.Select();
            }
            else if (keyboard.escapeKey.wasPressedThisFrame)
            {
                panel.Search.text = string.Empty;
            }
            else if (keyboard.downArrowKey.wasPressedThisFrame)
            {
                stepGuest(1);
            }
            else if (keyboard.upArrowKey.wasPressedThisFrame)
            {
                stepGuest(-1);
            }
            else if (keyboard.pageDownKey.wasPressedThisFrame)
            {
                stepGuest(PAGE);
            }
            else if (keyboard.pageUpKey.wasPressedThisFrame)
            {
                stepGuest(-PAGE);
            }
            else
            {
                return false;
            }

            return true;
        }

        private void ReadForGuest(Keyboard keyboard)
        {
            if (keyboard.rightArrowKey.wasPressedThisFrame)
            {
                stepSequence(1);
            }
            else if (keyboard.leftArrowKey.wasPressedThisFrame)
            {
                stepSequence(-1);
            }
            else if (keyboard.spaceKey.wasPressedThisFrame)
            {
                rehearsal.TogglePause();
            }
            else if (keyboard.commaKey.wasPressedThisFrame)
            {
                rehearsal.Step(-1);
            }
            else if (keyboard.periodKey.wasPressedThisFrame)
            {
                rehearsal.Step(1);
            }
            else if (keyboard.fKey.wasPressedThisFrame)
            {
                frame();
            }
        }
    }
}
