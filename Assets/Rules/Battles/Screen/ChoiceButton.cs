using System;
using Overdue.Painting;

namespace Overdue.Battles
{
    /// <summary>Something with a picture that can be clicked: a command, an icon, a face or a place.</summary>
    internal sealed class ChoiceButton
    {
        private readonly string path;
        private readonly string usual;
        private readonly string ending;
        private string name;

        /// <param name="path">What the paths of its pictures begin with, before its name.</param>
        /// <param name="usual">What stands behind the name in that of its usual picture.</param>
        /// <param name="ending">What the paths end with.</param>
        /// <param name="pointed">What comes of it when the pointer comes onto it.</param>
        /// <param name="clicked">What comes of a click.</param>
        public ChoiceButton(
            int size, int top, string path, string usual, string ending, Action pointed, Action clicked)
        {
            this.path = path;
            this.usual = usual;
            this.ending = ending;
            Pointed = pointed;
            Clicked = clicked;
            Control = new PushButton(0, top) { Width = size, Height = size, NeverHasKeys = true };
        }

        public PushButton Control { get; }

        public Action Pointed { get; }

        public Action Clicked { get; }

        /// <summary>What it is of, in the names of its pictures.</summary>
        public string Name
        {
            get => name;
            set
            {
                if (name != value)
                {
                    name = value;
                    Control.Picture = path + name + usual + ending;
                    Control.BrightPicture = path + name + "_lite" + ending;
                    Control.DimPicture = path + name + "_dark" + ending;
                    Control.PressedPicture = Control.DimPicture;
                }
            }
        }
    }
}
