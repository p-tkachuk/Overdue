namespace Overdue.Maps
{
    /// <summary>How a face looks, and whether it has a lightmap if the file has one for it.</summary>
    internal sealed class FaceLook
    {
        public FaceLook(Surface surface, bool isLit)
        {
            Surface = surface;
            IsLit = isLit;
        }

        public Surface Surface { get; }

        /// <summary>If not, it is drawn as if in full light.</summary>
        public bool IsLit { get; }
    }
}
