using System;
using Overdue.Pictures;
using UnityEngine;
using UnityEngine.Rendering;

namespace Overdue.Unity.Interface
{
    /// <summary>A picture on the graphics card. It owns what Unity has of it.</summary>
    internal class KeptPicture : IDisposable
    {
        /// <summary>One that stands still.</summary>
        public KeptPicture(Picture picture)
            : this(picture, picture, picture.IsTraced ? picture.Pixels : PicturePixels.Of(picture), false)
        {
            IsTraced = picture.IsTraced;
        }

        /// <param name="source">What it is known by.</param>
        /// <param name="pixels">In the order of <see cref="Picture.Pixels"/>.</param>
        /// <param name="mayChange">Whether other pixels follow.</param>
        protected KeptPicture(object source, Picture picture, byte[] pixels, bool mayChange)
        {
            Source = source;
            Texture = new Texture2D(picture.Width, picture.Height, TextureFormat.RGBA32, false, linear: true)
            {
                name = "Picture of the interface",
                hideFlags = HideFlags.HideAndDontSave,
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp,
            };
            Texture.LoadRawTextureData(pixels);
            Texture.Apply(updateMipmaps: false, makeNoLongerReadable: !mayChange);
        }

        /// <summary>The <see cref="Picture"/> or the <see cref="PlayedPicture"/> that it was made of.</summary>
        public object Source { get; }

        /// <summary>With the top row of the picture first.</summary>
        public Texture2D Texture { get; }

        /// <summary>As <see cref="Picture.IsTraced"/> says.</summary>
        public bool IsTraced { get; }

        /// <summary>In which of all frames it was seen last.</summary>
        public long SeenIn { get; private set; }

        /// <summary>To be asked in each frame in which it is seen: from then on it is as it is now.</summary>
        /// <param name="frame">The number of the frame.</param>
        public virtual void See(long frame) => SeenIn = frame;

        /// <param name="screen">Where the game's screen lies in the picture that is drawn.</param>
        public virtual PictureEdges EdgesOn(in GameScreen screen) =>
            screen.IsWhole ? PictureEdges.Squares : PictureEdges.Smooth;

        public void Dispose() => CoreUtils.Destroy(Texture);
    }
}
