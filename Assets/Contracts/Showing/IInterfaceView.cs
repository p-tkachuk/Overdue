namespace Overdue.Showing
{
    /// <summary>
    /// What lies over the level as it is seen: windows, menus, letters and the pointer. Kept by Unity/Interface, and in
    /// tests by one that does nothing; asked by Play.
    /// </summary>
    public interface IInterfaceView
    {
        /// <summary>
        /// Shows the veil and the cutouts of a frame, in place of those of the frame before. Asked once a frame, after
        /// the level's view, also while there is no level.
        /// </summary>
        void Show(Shown shown);
    }
}
