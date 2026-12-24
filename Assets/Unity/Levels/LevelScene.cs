using System;
using System.Collections;
using System.Collections.Generic;
using Overdue.Levels;
using Overdue.Maps;
using Overdue.Showing;
using Overdue.Timing;
using UnityEngine;
using UnityEngine.Rendering;

namespace Overdue.Unity.Levels
{
    /// <summary>
    /// One level as Unity draws it. It owns all that Unity has of it: when it is let go of, nothing is left.
    /// </summary>
    internal sealed class LevelScene : IDisposable
    {
        private readonly LevelShaders shaders;
        private readonly GameObject root;
        private readonly ISight sight;
        private readonly PictureShelf shelf;
        private readonly LevelFaces faces;
        private readonly SkyBox sky;
        private readonly List<FogCloud> clouds = new List<FogCloud>();

        // The time in the level when it was shown last; null before the first time.
        private double? shownAt;

        /// <param name="makeShelf">Gives an empty one for pictures.</param>
        public LevelScene(Level level, LevelShaders shaders, Func<PictureShelf> makeShelf)
        {
            Level = level;
            this.shaders = shaders;
            root = UnityObjects.MakePlace("Level", null);
            root.SetActive(false);
            sight = level.Map.Sight();
            shelf = makeShelf();
            faces = new LevelFaces(level, shelf, shaders.Surface, root.transform);
            sky = new SkyBox(shaders.Sky, makeShelf, root.transform);
        }

        public Level Level { get; }

        /// <summary>
        /// Makes all that it takes, one piece at each step. Until it is shown nothing of it is drawn.
        /// </summary>
        public IEnumerable Make()
        {
            foreach (object step in faces.Make())
            {
                yield return step;
            }

            foreach (object step in sky.Take(Level.Weather.Sky))
            {
                yield return step;
            }

            foreach (FogBody fog in Level.Map.Fogs)
            {
                clouds.Add(new FogCloud(fog, shaders.FogBody, root.transform));
                yield return null;
            }
        }

        /// <param name="camera">Looks from the eye already.</param>
        public void Show(Shown shown, float share, LevelCamera camera)
        {
            double seconds = (Level.Ticks + (double)share) * Clock.TICK;
            var passed = (float)Math.Max(seconds - (shownAt ?? seconds), 0);
            shownAt = seconds;
            bool mayDiffer = sight.LookFrom(shown.Eye.Place, Level.OpenPassages);
            faces.Show(seconds, passed, share, shown.WaterSwell, sight, mayDiffer, camera);
            sky.Show(Level.Weather, sight, camera, shown.Eye.Place, share);
            EverywhereFog.Show(Level.Weather.Fog);
            foreach (FogCloud cloud in clouds)
            {
                cloud.Show(Level.Ticks);
            }

            if (!root.activeSelf)
            {
                root.SetActive(true);
            }
        }

        public void Dispose()
        {
            // While the game runs Unity destroys things only at the end of the frame.
            root.SetActive(false);
            foreach (FogCloud cloud in clouds)
            {
                cloud.Dispose();
            }

            sky.Dispose();
            faces.Dispose();
            shelf.Dispose();
            CoreUtils.Destroy(root);
            EverywhereFog.Clear();
        }
    }
}
