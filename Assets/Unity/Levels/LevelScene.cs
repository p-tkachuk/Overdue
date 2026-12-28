using System;
using System.Collections;
using System.Collections.Generic;
using Overdue.Chance;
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
        /// <summary>What a step of <see cref="Make"/> gives that has nothing to do but to wait for a file.</summary>
        public static readonly object WAITING = new object();

        private readonly LevelShaders shaders;
        private readonly GameObject root;
        private readonly ISight sight;
        private readonly PictureShelf shelf;
        private readonly LevelFaces faces;
        private readonly LevelThings things;
        private readonly LevelPatches patches;
        private readonly SkyBox sky;
        private readonly List<FogCloud> clouds = new List<FogCloud>();

        // The time in the level when it was shown last; null before the first time.
        private double? shownAt;

        /// <param name="makeShelf">Gives an empty one for pictures.</param>
        /// <param name="models">For people and things.</param>
        /// <param name="dice">For their colours that are made by chance.</param>
        public LevelScene(
            Level level, LevelShaders shaders, Func<PictureShelf> makeShelf, ModelSource models, Dice dice)
        {
            Level = level;
            this.shaders = shaders;
            root = UnityObjects.MakePlace("Level", null);
            root.SetActive(false);
            sight = level.Map.Sight();
            shelf = makeShelf();
            faces = new LevelFaces(level, shelf, shaders.Surface, root.transform);
            things = new LevelThings(level, sight, models, shelf, shaders.Model, dice, root.transform);
            patches = new LevelPatches(shaders.Patch, root.transform);
            sky = new SkyBox(shaders.Sky, makeShelf, root.transform);
        }

        public Level Level { get; }

        /// <summary>
        /// Makes all that it takes, one piece at each step. Until it is shown nothing of it is drawn.
        /// </summary>
        public IEnumerable Make()
        {
            // They are read while all the rest is made.
            things.AskAhead();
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

            foreach (object step in things.Make())
            {
                yield return step;
            }
        }

        /// <param name="camera">Looks from the eye already.</param>
        public void Show(Shown shown, float share, LevelCamera camera)
        {
            double seconds = (Level.Ticks + (double)share) * Clock.TICK;
            var passed = (float)Math.Max(seconds - (shownAt ?? seconds), 0);
            shownAt = seconds;

            // Unity takes no notice of what is below it before, and the things have to be sorted.
            if (!root.activeSelf)
            {
                root.SetActive(true);
            }

            bool mayDiffer = sight.LookFrom(shown.Eye.Place, Level.OpenPassages);
            faces.Show(seconds, share, shown.WaterSwell, sight, mayDiffer, camera);
            things.Show(shown, seconds, passed, share, camera);
            patches.Show(shown.Patches);
            SeenThroughOrder.Arrange(things.Sorted, patches, shown.Eye.Place);
            shelf.Advance(passed);
            sky.Show(Level.Weather, sight, camera, shown.Eye.Place, share);
            EverywhereFog.Show(Level.Weather.Fog);
            foreach (FogCloud cloud in clouds)
            {
                cloud.Show(Level.Ticks);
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
            patches.Dispose();
            things.Dispose();
            faces.Dispose();
            shelf.Dispose();
            CoreUtils.Destroy(root);
            EverywhereFog.Clear();
        }
    }
}
