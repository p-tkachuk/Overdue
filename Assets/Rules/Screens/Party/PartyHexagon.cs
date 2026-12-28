using System.Numerics;
using Overdue.Painting;

namespace Overdue.Screens
{
    /// <summary>One of the hexagons with which the player says whom the page is about.</summary>
    internal sealed class PartyHexagon
    {
        private const int WIDTH = 60, HEIGHT = 28;

        // Null for that of the party, whose pictures never change.
        private readonly string picture, dim, bright;

        /// <param name="name">Whose it is; null for that of the party.</param>
        /// <param name="x">The left side of its picture, not of its button.</param>
        /// <param name="down">How far its button is below the top of its picture.</param>
        /// <param name="color">What its pictures are called by; null for that of the party.</param>
        /// <param name="face">What the pictures of the face are called by; null for that of the party.</param>
        public PartyHexagon(string name, int x, int y, int down, string color, string face)
        {
            Name = name;
            Place = new Vector2(x, y);
            Button = new PushButton(x + 2, y + down) { Width = WIDTH, Height = HEIGHT, Ways = new Ways() };
            if (color != null)
            {
                picture = PartyPictures.Hexagon(color);
                dim = PartyPictures.DimHexagon(color);
                bright = PartyPictures.BrightHexagon(color);
                Face = PartyPictures.Face(face);
                DimFace = PartyPictures.DimFace(face);
            }
        }

        /// <summary>Whose it is; null for that of the party.</summary>
        public string Name { get; }

        /// <summary>The upper left corner of the pictures behind and over its button.</summary>
        public Vector2 Place { get; }

        public PushButton Button { get; }

        /// <summary>The face of somebody in the party; null for the hexagon of the party.</summary>
        public string Face { get; }

        /// <summary>The face of somebody who is not in it.</summary>
        public string DimFace { get; }

        /// <summary>Gives the button the pictures for who is there now. Not for that of the party.</summary>
        /// <param name="isThere">Whether he has a record.</param>
        public void Dress(bool isThere, bool isInParty)
        {
            Button.Picture = isInParty ? picture : dim;
            Button.BrightPicture = Button.PressedPicture = isThere ? bright : dim;
            Button.DimPicture = dim;
        }
    }
}
