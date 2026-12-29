using System;
using System.Collections;
using System.Diagnostics;
using Overdue.Chance;
using Overdue.Files;
using Overdue.Levels;
using Overdue.Pictures;
using Overdue.Showing;
using UnityEngine;

namespace Overdue.Unity.Levels
{
    /// <summary>
    /// Draws a level with Unity: its walls, doors, water, glass, sky and fog, and the people and things in it, as the
    /// level says that they are now, with the pointer, and the smoke and sparks of each frame. To be disposed of at the
    /// end of the program.
    /// </summary>
    public sealed class LevelView : ILevelView, IDisposable
    {
        private readonly LevelShaders shaders;
        private readonly ModelSource models;
        private readonly Dice dice;
        private readonly Func<PictureShelf> makeShelf;
        private readonly LevelCamera camera;
        private readonly Gamma gamma;

        // Null without a level.
        private LevelScene scene;

        // What is still to be made of it; null when all is there.
        private IEnumerator steps;

        /// <param name="camera">The view's own from now on, but for what it draws into.</param>
        /// <param name="missing">Is shown for each picture that is not there.</param>
        /// <param name="dice">For pictures that move by chance, and for colours that are made by it.</param>
        /// <param name="models">For people and things, and the pointer.</param>
        public LevelView(
            Camera camera, IKept<Picture> pictures, Picture missing, LevelShaders shaders, Dice dice,
            ModelSource models)
        {
            this.shaders = shaders;
            this.models = models;
            this.dice = dice;
            makeShelf = () => new PictureShelf(pictures, missing, dice);
            this.camera = new LevelCamera(camera);
            gamma = new Gamma(this.camera, shaders.Gamma);
        }

        /// <summary>
        /// Whether a wide window shows no more of open space at its sides (<see cref="Eye.IsInSpace"/>) than the usual
        /// picture does, and less above and below. Otherwise it shows more at the sides, as everywhere.
        /// </summary>
        public bool FitsSpace
        {
            get => camera.FitsSpace;
            set => camera.FitsSpace = value;
        }

        public bool Prepare(Level level, float milliseconds)
        {
            if (scene?.Level != level)
            {
                Drop();
                scene = new LevelScene(level, shaders, makeShelf, models, dice);
                steps = scene.Make().GetEnumerator();
            }

            var time = Stopwatch.StartNew();
            while (steps != null)
            {
                if (!steps.MoveNext())
                {
                    steps = null;
                }
                else if (steps.Current == LevelScene.WAITING || time.Elapsed.TotalMilliseconds >= milliseconds)
                {
                    return false;
                }
            }

            return true;
        }

        public void Show(Shown shown, float share)
        {
            gamma.Value = shown.Gamma;
            if (scene != null && steps == null)
            {
                camera.Look(shown.Eye);
                scene.Show(shown, share, camera);
            }
        }

        public Picture Photograph(int width, int height) => scene != null && steps == null
            ? camera.Photograph(width, height)
            : LevelPhotograph.Black(width, height);

        public void Drop()
        {
            steps = null;
            scene?.Dispose();
            scene = null;
        }

        public void Dispose()
        {
            Drop();
            gamma.Dispose();
            camera.Dispose();
        }
    }
}
