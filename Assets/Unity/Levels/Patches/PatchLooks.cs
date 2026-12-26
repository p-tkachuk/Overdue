using System;
using System.Collections.Generic;
using Overdue.Pictures;
using Overdue.Showing;
using UnityEngine;

namespace Overdue.Unity.Levels
{
    /// <summary>
    /// The looks of all paints that a level has had, each made when it is asked for the first time. It owns them and
    /// their pictures.
    /// </summary>
    internal sealed class PatchLooks : IDisposable
    {
        private readonly Shader shader;
        private readonly Dictionary<PatchPaint, PatchLook> looks = new Dictionary<PatchPaint, PatchLook>();

        // By whether they are repeated. Nobody says what they are called.
        private readonly Dictionary<(Picture, bool), LevelPicture> pictures =
            new Dictionary<(Picture, bool), LevelPicture>();

        public PatchLooks(Shader shader)
        {
            this.shader = shader;
        }

        public PatchLook Get(PatchPaint paint)
        {
            if (!looks.TryGetValue(paint, out PatchLook look))
            {
                LevelPicture picture = paint.Picture == null ? null : PictureOf(paint);
                look = new PatchLook(paint, picture, shader);
                looks.Add(paint, look);
            }

            return look;
        }

        public void Dispose()
        {
            foreach (PatchLook look in looks.Values)
            {
                look.Dispose();
            }

            foreach (LevelPicture picture in pictures.Values)
            {
                picture.Dispose();
            }

            looks.Clear();
            pictures.Clear();
        }

        private LevelPicture PictureOf(PatchPaint paint)
        {
            (Picture, bool) key = (paint.Picture, paint.IsRepeated);
            if (!pictures.TryGetValue(key, out LevelPicture picture))
            {
                // One that is not repeated is needed just as those of the sky are.
                picture = LevelPicture.Of(
                    "Picture of patches", paint.Picture, paint.IsRepeated ? PictureKind.OnFaces : PictureKind.OfSky);
                pictures.Add(key, picture);
            }

            return picture;
        }
    }
}
