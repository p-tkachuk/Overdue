using System;
using System.Collections.Generic;
using System.Linq;
using Overdue.Models;
using UnityEngine;

namespace Overdue.Unity.Levels
{
    /// <summary>
    /// One of the looks of a model, and what is drawn of a thing that has it. All things with the look share it.
    /// </summary>
    internal sealed class LookForm
    {
        /// <summary>For <see cref="Drawing.Light"/>.</summary>
        public const int NO_LIGHT = -1;

        private static readonly int BLENDS = Enum.GetValues(typeof(Blend)).Length;

        private readonly ModelLook look;
        private readonly PassShelf shelf;
        private readonly PassLight[] lights;

        // By the blend of the thing, for those that do not glow first. Null for those that nobody has asked for.
        private readonly Arrangement[] arrangements = new Arrangement[2 * BLENDS];

        public LookForm(ModelForm form, ModelLook look, PassShelf shelf)
        {
            Form = form;
            this.look = look;
            this.shelf = shelf;
            lights = Passes.Select(pass => pass.Light).Where(light => light != PassLight.None).Distinct().ToArray();
        }

        public ModelForm Form { get; }

        /// <summary>Which lights its passes take, each once.</summary>
        public IReadOnlyList<PassLight> Lights => lights;

        /// <summary>All of its passes.</summary>
        public IEnumerable<Pass> Passes =>
            look.Skins.SelectMany(skin => skin.Again == null ? skin.Passes : skin.Passes.Concat(skin.Again.Passes));

        /// <param name="blend">
        /// <see cref="Blend.Covers"/> for a thing that is drawn as its model says; or else how all of it is seen
        /// through.
        /// </param>
        public Arrangement For(Blend blend, bool isGlowing) =>
            arrangements[(int)blend + (isGlowing ? BLENDS : 0)] ??= Arrange(blend, isGlowing);

        private Arrangement Arrange(Blend blend, bool isGlowing)
        {
            bool isSeenThrough = blend != Blend.Covers;
            var solid = new List<Drawing>();
            var sorted = new List<Drawing>();
            for (int surface = 0; surface < look.Skins.Count; surface++)
            {
                Skin skin = look.Skins[surface];
                bool isSorted = skin.Again == null && (skin.IsSorted || isSeenThrough);
                AddPasses(isSorted ? sorted : solid, surface, skin, blend, isSorted);
                if (skin.Again != null)
                {
                    AddPasses(sorted, surface, skin.Again, blend, true);
                }
            }

            for (int surface = 0; isGlowing && surface < look.Skins.Count; surface++)
            {
                Skin skin = look.Skins[surface];
                if (skin.Again != null)
                {
                    Add(sorted, surface, shelf.Glow, null, skin.Passes[0].Light, AlphaFrom.Glow);
                }
                else if (isSeenThrough)
                {
                    AddPasses(sorted, surface, skin, blend, true, AlphaFrom.Glow);
                }
            }

            return new Arrangement(solid.ToArray(), sorted.ToArray());
        }

        // The alpha is that of the thing where the pass or the blend of the thing asks for it, if nothing else is said.
        private void AddPasses(
            List<Drawing> drawings, int surface, Skin skin, Blend blend, bool isSorted, AlphaFrom? alpha = null)
        {
            foreach (Pass pass in skin.Passes)
            {
                PassLook shown = shelf.Get(pass);
                bool takesThings = blend != Blend.Covers || pass.TakesThingsAlpha;
                Add(
                    drawings, surface, shown.MaterialFor(blend, isSorted), shown, pass.Light,
                    alpha ?? (takesThings ? AlphaFrom.Thing : AlphaFrom.Itself));
            }
        }

        private void Add(
            List<Drawing> drawings, int surface, Material material, PassLook pass, PassLight light, AlphaFrom alpha)
        {
            Mesh mesh = Form.Meshes[surface];
            if (mesh != null)
            {
                int index = light == PassLight.None ? NO_LIGHT : Array.IndexOf(lights, light);
                drawings.Add(new Drawing(mesh, material, pass, index, alpha));
            }
        }
    }
}
