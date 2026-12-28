using System.Collections.Generic;
using System.Numerics;
using Overdue.Painting;
using Overdue.Parties;
using Overdue.Showing;
using Overdue.Stories;

namespace Overdue.Screens
{
    /// <summary>
    /// What the party's page shows of its members in bars and figures, each with the box round it. It reads the records
    /// at each painting, and changes nothing in them. Kept by the part Screens; asked by its page of the party. Used by
    /// one thread.
    /// </summary>
    public interface IMemberSheets
    {
        /// <summary>
        /// The row of the shields, one of the sixteen of the figures. <see cref="PaintFigures"/> leaves its place free:
        /// the page puts it on its board while the figures are shown, says where the keys lead from it, and does what
        /// the player sets with it. Each <see cref="Frame"/> gives it the number of the record again, so the page takes
        /// what the player sets with <see cref="NumberSlider.Changed"/>. It is dim for a member without shields, for
        /// nobody, and while something is compared.
        /// </summary>
        NumberSlider Shields { get; }

        /// <summary>
        /// Whom <see cref="PaintFigures"/> and <see cref="PaintSkills"/> show from now on. Nothing is compared then.
        /// The bars of the figures fill up anew each time, those of the skills only for another member than before.
        /// </summary>
        /// <param name="member">
        /// Null for nobody: then nothing of the two is painted. A page that goes away shows nobody, so that all fills
        /// up when it comes back.
        /// </param>
        void Show(Story story, Member member);

        /// <summary>
        /// The figures show what gets better and worse with something else on. <see cref="Show"/> forgets it, and while
        /// nobody is shown nothing comes of it.
        /// </summary>
        /// <param name="changed">
        /// The member that is shown as he would be, as <see cref="IThings.With"/> gives him; null for nothing to
        /// compare.
        /// </param>
        /// <param name="slot">Where he would have it on, or nothing any more.</param>
        void Compare(Member changed, Slot slot);

        /// <summary>
        /// One frame while the figures are shown: <see cref="Shields"/> goes along with the records and the time.
        /// </summary>
        void Frame();

        /// <summary>Adds the box with the name and the level, and the rows of figures.</summary>
        void PaintFigures(List<Cutout> to);

        /// <summary>Adds the box of the skills: that for the world, and those for battles by what they cost.</summary>
        void PaintSkills(List<Cutout> to);

        /// <summary>Adds the box with a row for each who is in the party or has been.</summary>
        void PaintParty(List<Cutout> to, Story story);

        /// <summary>
        /// Adds a bar with a member's health, and one with NRG and shields below it. They have no box of their own.
        /// </summary>
        /// <param name="from">The upper left corner of the first bar.</param>
        void PaintGauges(List<Cutout> to, Vector2 from, Member member);
    }
}
