using System.Collections.Generic;
using Overdue.Holding;
using Overdue.Settings;

namespace Overdue.Skills
{
    /// <summary>What the keys do while the photo camera is out.</summary>
    internal sealed class CameraKeys
    {
        // With what the player walks, he looks nearer and farther and goes through the places.
        private static readonly (string OfPlayer, string Line)[] INSTEAD =
        {
            ("+forward", PhotoLines.BEGIN_ZOOM_IN),
            ("+back", PhotoLines.BEGIN_ZOOM_OUT),
            ("+moveleft", PhotoLines.LEFT),
            ("+moveright", PhotoLines.RIGHT),
        };

        // The keys that are always the camera's, with blanks between them.
        private static readonly (string Line, string Keys)[] OWN =
        {
            (PhotoLines.BEGIN_ZOOM_IN, "KP_UPARROW UPARROW"),
            (PhotoLines.BEGIN_ZOOM_OUT, "KP_DOWNARROW DOWNARROW"),
            (PhotoLines.LEFT, "KP_LEFTARROW LEFTARROW KP_MINUS - MWHEELDOWN KP_PGDN PGDN"),
            (PhotoLines.RIGHT, "KP_RIGHTARROW RIGHTARROW KP_PLUS + = TAB MWHEELUP KP_PGUP PGUP"),
            (PhotoLines.GO_TO + " 0", "KP_HOME HOME"),
            (PhotoLines.GO_TO + " 11", "KP_END END"),
            (PhotoLines.DELETE, "BACKSPACE KP_DEL DEL"),
            (PhotoLines.SNAPSHOT, "SPACE KP_5 KP_INS INS ENTER KP_ENTER"),
            (PhotoLines.OFF, "ESCAPE F1 F2 F3 F4 F5 F6 F7 F8 F9 F10 F11 F12"),
            (PhotoLines.BEGIN_HELP, "/"),
        };

        private readonly IKeys keys;
        private readonly Holds holds;

        public CameraKeys(IKeys keys, Holds holds)
        {
            this.keys = keys;
            this.holds = holds;
        }

        /// <summary>
        /// Gives the keys the lines of the camera, in a set over the one in use, and takes them from the player.
        /// </summary>
        public void Take()
        {
            // Without room for one more set, those lines go into the one that is in use.
            keys.Push();
            foreach ((string ofPlayer, string line) in INSTEAD)
            {
                Bind(keys.KeysOf(ofPlayer), line);
            }

            foreach ((string line, string names) in OWN)
            {
                Bind(names.Split(' '), line);
            }

            holds.Take(Holder.Photographing, Things.Keys);
        }

        /// <summary>Gives them back. It takes away the set that is in use by then, whoever has pushed it.</summary>
        public void GiveBack()
        {
            holds.LetGo(Holder.Photographing, Things.Keys);
            keys.Remove(keys.InUse);
        }

        /// <param name="names">Empty ones are passed over.</param>
        private void Bind(IReadOnlyList<string> names, string line)
        {
            foreach (string name in names)
            {
                if (name.Length > 0)
                {
                    keys.Bind(name, line);
                }
            }
        }
    }
}
