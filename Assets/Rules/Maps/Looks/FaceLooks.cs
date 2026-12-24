using System.Collections.Generic;
using System.IO;
using static Overdue.Maps.FinishFlags;

namespace Overdue.Maps
{
    /// <summary>
    /// How the faces of a map look: by their finish, their picture, and what their body is. Faces that look the same
    /// get the same surface.
    /// </summary>
    internal sealed class FaceLooks
    {
        private const float FULL = 1f;
        private const float DIM = 0.5f;
        private const float THIN_OPACITY = 0.33f;
        private const float THICK_OPACITY = 0.66f;

        private const float HALF = 0.5f;
        private const float QUARTER = 0.25f;

        // How fast a picture drifts on water of full strength; on all else it is 1.
        private const float WATER_DRIFT = 0.5f;

        private readonly MapFile map;
        private readonly MapPictures pictures;
        private readonly PictureTurns turns;
        private readonly bool hasLight;

        // Null for one that is not drawn.
        private readonly Dictionary<(int Finish, BodyKind Body), FaceLook> looks =
            new Dictionary<(int, BodyKind), FaceLook>();

        // By all that is in them.
        private readonly Dictionary<(string, Cover, float, float, float, bool, float, bool), Surface> surfaces =
            new Dictionary<(string, Cover, float, float, float, bool, float, bool), Surface>();

        public FaceLooks(MapFile map, MapPictures pictures)
        {
            this.map = map;
            this.pictures = pictures;
            turns = new PictureTurns(map.Finishes);
            hasLight = map.Light.Length > 0;
        }

        /// <summary>How a face looks; null when it is not drawn.</summary>
        /// <exception cref="InvalidDataException">The map is damaged.</exception>
        public FaceLook Get(int finish, BodyKind body)
        {
            if (!looks.TryGetValue((finish, body), out FaceLook look))
            {
                look = Make(finish, body);
                looks.Add((finish, body), look);
            }

            return look;
        }

        private static bool IsHidden(uint flags, BodyKind body)
        {
            if (Has(flags, HIDDEN) && !Has(flags, SKY))
            {
                return true;
            }

            return body == BodyKind.World ? Has(flags, SKY) : Has(flags, FOG);
        }

        private FaceLook Make(int number, BodyKind body)
        {
            FileFinish finish = map.Finishes[number];
            string name = MapPictures.NameOf(finish.Picture);
            if (IsHidden(finish.Flags, body) || pictures.IsInvisible(name))
            {
                return null;
            }

            (Cover cover, float brightness, float opacity, bool isLit) = Choose(finish.Flags, name);
            if (!hasLight && cover == Cover.SeeThrough)
            {
                brightness = FULL;
                opacity = FULL;
            }

            // What would be sky on the world is in full light on other bodies.
            isLit &= !Has(finish.Flags, SKY);
            IReadOnlyList<string> shown = turns.Get(number, cover == Cover.SeeThrough ? BodyKind.Other : body);
            return new FaceLook(MakeSurface(finish.Flags, shown, cover, brightness, opacity), isLit);
        }

        private (Cover Cover, float Brightness, float Opacity, bool IsLit) Choose(uint flags, string name)
        {
            bool isWater = Has(flags, WATER);
            bool hasAlpha = pictures.HasAlpha(name);
            if (pictures.IsCutOut(name))
            {
                return (Cover.CutOut, FULL, FULL, true);
            }

            if (hasAlpha && !isWater)
            {
                return (Cover.SeeThrough, FULL, FULL, true);
            }

            if (hasAlpha || Has(flags, THIN))
            {
                return (Cover.SeeThrough, DIM, THIN_OPACITY, false);
            }

            if (Has(flags, THICK))
            {
                return (Cover.SeeThrough, DIM, THICK_OPACITY, false);
            }

            return (Cover.Solid, isWater ? DIM : FULL, FULL, !isWater);
        }

        private Surface MakeSurface(
            uint flags, IReadOnlyList<string> shown, Cover cover, float brightness, float opacity)
        {
            bool isWater = Has(flags, WATER);
            float strength = Strength(flags);
            float drift = !Has(flags, DRIFTS) ? 0 : isWater ? strength * WATER_DRIFT : FULL;
            float wave = isWater && !Has(flags, STILL) ? strength : 0;
            bool isWaveShaded = wave > 0 && (hasLight || cover != Cover.SeeThrough);

            // No name of a picture has a line end in it.
            var key = (string.Join("\n", shown), cover, brightness, opacity, drift, isWater, wave, isWaveShaded);
            if (!surfaces.TryGetValue(key, out Surface surface))
            {
                float perSecond = shown.Count > 1 ? PictureTurns.PER_SECOND : 0;
                surface = new Surface(
                    shown, perSecond, cover, brightness, opacity, drift, isWater, wave, isWaveShaded);
                surfaces.Add(key, surface);
            }

            return surface;
        }

        // How strong the waves and the drift of water are.
        private static float Strength(uint flags) =>
            (Has(flags, HALF_STRENGTH) ? HALF : FULL) - (Has(flags, QUARTER_LESS) ? QUARTER : 0);
    }
}
