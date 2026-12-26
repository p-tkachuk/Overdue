namespace Overdue.Unity.Levels
{
    /// <summary>What a picture is needed for, which says how it is seen from afar and beyond its edges.</summary>
    internal enum PictureKind
    {
        /// <summary>Repeated, and with smaller copies for the distance.</summary>
        OnFaces,

        /// <summary>The same, but not repeated.</summary>
        UpToRim,

        /// <summary>Repeated, and without smaller copies, in which its holes would close.</summary>
        WithHoles,

        /// <summary>
        /// Neither repeated nor with smaller copies, whatever the player chooses for what is seen at a slant.
        /// </summary>
        OfSky,
    }
}
