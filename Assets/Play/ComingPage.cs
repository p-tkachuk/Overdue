using System;
using System.Collections.Generic;
using Overdue.Menus;
using Overdue.Painting;
using Overdue.Showing;

namespace Overdue.Play
{
    /// <summary>Stands in for a page of the menus that is not written yet: its bar is dim, and nothing opens it.</summary>
    internal sealed class ComingPage : IMenuPage
    {
        public ComingPage(string name) => Name = name;

        public string Name { get; }

        public string Help => string.Empty;

        public bool CanOpen => false;

        public Control First => null;

        public Control Last => null;

        public bool MayLeave(bool closes, Action go) => true;

        public void Open(IMenuDesk desk)
        {
        }

        public void Show(int item)
        {
        }

        public void Hide()
        {
        }

        public void Frame()
        {
        }

        public bool Press(string key, HeldKeys held) => false;

        public void PaintUnder(List<Cutout> to)
        {
        }

        public void PaintOver(List<Cutout> to)
        {
        }
    }
}
