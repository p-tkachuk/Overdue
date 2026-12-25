using System.Collections.Generic;
using Overdue.Models;
using UnityEngine;

namespace Overdue.Unity.Levels
{
    /// <summary>The looks of all passes in a level, each made when it is asked for the first time.</summary>
    internal sealed class PassShelf
    {
        private readonly PictureShelf pictures;
        private readonly ModelMaterials materials;
        private readonly Dictionary<Pass, PassLook> looks = new Dictionary<Pass, PassLook>();

        public PassShelf(PictureShelf pictures, ModelMaterials materials)
        {
            this.pictures = pictures;
            this.materials = materials;
            Glow = materials.Make(
                new Pass(null, Blend.Adds, writesDepth: false), null, DrawingOrder.SEEN_THROUGH);
        }

        /// <summary>For a surface that glows without its picture: its light is added.</summary>
        public Material Glow { get; }

        public PassLook Get(Pass pass)
        {
            if (!looks.TryGetValue(pass, out PassLook look))
            {
                PictureKind kind = pass.IsRepeated ? PictureKind.OnFaces : PictureKind.UpToRim;
                look = new PassLook(pass, pictures.Get(pass.Picture, kind), materials);
                looks.Add(pass, look);
            }

            return look;
        }
    }
}
