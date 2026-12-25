using System;
using UnityEngine;

namespace Overdue.Unity.Levels
{
    /// <summary>
    /// The shaders that draw a level. They are given and not looked up by name, so that a built program has them: the
    /// first component of the scene holds them.
    /// </summary>
    [Serializable]
    public sealed class LevelShaders
    {
        [SerializeField] private Shader surface;
        [SerializeField] private Shader sky;
        [SerializeField] private Shader fogBody;
        [SerializeField] private Shader gamma;
        [SerializeField] private Shader model;

        public LevelShaders(Shader surface, Shader sky, Shader fogBody, Shader gamma, Shader model)
        {
            this.surface = surface;
            this.sky = sky;
            this.fogBody = fogBody;
            this.gamma = gamma;
            this.model = model;
        }

        /// <summary>For the faces of the map.</summary>
        public Shader Surface => surface;

        public Shader Sky => sky;

        /// <summary>For the bodies that are fog.</summary>
        public Shader FogBody => fogBody;

        /// <summary>For the finished picture.</summary>
        public Shader Gamma => gamma;

        /// <summary>For people and things, and for the square.</summary>
        public Shader Model => model;
    }
}
