using System;
using UnityEngine;

namespace Overdue.Unity.Interface
{
    /// <summary>
    /// The shaders that draw the interface. They are given and not looked up by name, so that a built program has them:
    /// the first component of the scene holds them.
    /// </summary>
    [Serializable]
    public sealed class InterfaceShaders
    {
        [SerializeField] private Shader cutout;
        [SerializeField] private Shader veil;

        public InterfaceShaders(Shader cutout, Shader veil)
        {
            this.cutout = cutout;
            this.veil = veil;
        }

        /// <summary>For the pieces.</summary>
        public Shader Cutout => cutout;

        /// <summary>For <see cref="Overdue.Showing.Shown.Veil"/>.</summary>
        public Shader Veil => veil;
    }
}
