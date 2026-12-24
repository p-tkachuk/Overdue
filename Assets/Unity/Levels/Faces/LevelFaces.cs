using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Overdue.Levels;
using Overdue.Maps;
using UnityEngine;

namespace Overdue.Unity.Levels
{
    /// <summary>All faces of a level: those of the world, and those of the bodies that go about in it.</summary>
    internal sealed class LevelFaces : IDisposable
    {
        private const int WORLD = 0;

        // So many lightmaps are painted in one step of the making.
        private const int PAINTED_AT_ONCE = 500;

        private readonly Level level;
        private readonly PictureShelf shelf;
        private readonly Shader shader;
        private readonly Transform parent;
        private readonly Dictionary<Surface, SurfaceLook> lookOf = new Dictionary<Surface, SurfaceLook>();
        private readonly List<SurfaceLook> changingLooks = new List<SurfaceLook>();
        private readonly List<FaceGroup> ofWorld = new List<FaceGroup>();

        // Those among them that change by themselves.
        private readonly List<FaceGroup> changingOfWorld = new List<FaceGroup>();

        // By the index of the body; null for the world, and for one without faces.
        private readonly BodyStand[] bodies;

        // By the index of the body: the thing that has it now.
        private readonly Entity[] thingOf;

        private ILightmaps lightmaps;
        private LightAtlas light;

        // Room for the triangles of any group of the world.
        private int[] scratch = new int[0];

        private bool hasLooked;

        /// <param name="shelf">For the pictures of the faces.</param>
        /// <param name="parent">Where Unity has the level.</param>
        public LevelFaces(Level level, PictureShelf shelf, Shader shader, Transform parent)
        {
            this.level = level;
            this.shelf = shelf;
            this.shader = shader;
            this.parent = parent;
            bodies = new BodyStand[level.Map.Bodies.Count];
            thingOf = new Entity[bodies.Length];
        }

        /// <summary>Makes all that they take, one piece at each step.</summary>
        public IEnumerable Make()
        {
            // Some have corners only, and show nothing.
            Face[] drawn = level.Map.Faces.Where(face => face.Triangles.Count > 0).ToArray();
            Surface[] surfaces = drawn.Select(face => face.Surface).Distinct().ToArray();
            foreach ((string name, PictureKind kind) in surfaces.SelectMany(PicturesOf).Distinct())
            {
                shelf.Get(name, kind);
                yield return null;
            }

            light = new LightAtlas(drawn);
            lightmaps = level.Map.Light();
            IReadOnlyList<Face> lit = lightmaps.Update(level.Lights);
            for (int index = 0; index < lit.Count; index++)
            {
                light.Paint(lightmaps, lit[index]);
                if (index % PAINTED_AT_ONCE == PAINTED_AT_ONCE - 1)
                {
                    yield return null;
                }
            }

            light.Send();
            yield return null;
            foreach (IGrouping<(int, Surface), Face> same in drawn.GroupBy(face => (face.Body, face.Surface)))
            {
                AddGroups(same.Key.Item1, LookOf(same.Key.Item2), same.ToArray());
                yield return null;
            }

            scratch = new int[ofWorld.Select(group => group.Size).DefaultIfEmpty().Max()];
        }

        /// <param name="seconds">The time in the level.</param>
        /// <param name="passed">How many seconds have gone by since the last time.</param>
        /// <param name="share">How far the time is from the last tick to the next.</param>
        /// <param name="swell">How much a quake raises the waves.</param>
        /// <param name="sight">Has looked from the eye.</param>
        /// <param name="mayDiffer">Whether other faces may be in sight than the last time.</param>
        public void Show(
            double seconds, float passed, float share, float swell, ISight sight, bool mayDiffer, LevelCamera camera)
        {
            foreach (SurfaceLook look in changingLooks)
            {
                look.Show(seconds, swell);
            }

            ShowWorld(sight, mayDiffer || !hasLooked, camera);
            hasLooked = true;
            ShowBodies(share, sight, camera);
            for (int index = 0; index < shelf.Moving.Count; index++)
            {
                shelf.Moving[index].Advance(passed);
            }

            ShowLight();
        }

        public void Dispose()
        {
            foreach (FaceGroup group in ofWorld)
            {
                group.Dispose();
            }

            foreach (BodyStand body in bodies)
            {
                body?.Dispose();
            }

            foreach (SurfaceLook look in lookOf.Values)
            {
                look.Dispose();
            }

            light?.Dispose();
        }

        private static IEnumerable<(string, PictureKind)> PicturesOf(Surface surface) =>
            surface.Pictures.Select(name => (name, KindFor(surface)));

        private static PictureKind KindFor(Surface surface) =>
            surface.Cover == Cover.CutOut ? PictureKind.WithHoles : PictureKind.OnFaces;

        private SurfaceLook LookOf(Surface surface)
        {
            if (!lookOf.TryGetValue(surface, out SurfaceLook look))
            {
                LevelPicture[] pictures = PicturesOf(surface)
                    .Select(wanted => shelf.Get(wanted.Item1, wanted.Item2)).ToArray();
                look = new SurfaceLook(surface, pictures, shader, light.Texture);
                lookOf.Add(surface, look);
                if (look.IsChanging)
                {
                    changingLooks.Add(look);
                }
            }

            return look;
        }

        // Of faces that are seen through each is drawn by itself, as Unity has to sort them.
        private void AddGroups(int body, SurfaceLook look, Face[] same)
        {
            IEnumerable<Face[]> together = look.IsSeenThrough ? same.Select(face => new[] { face }) : new[] { same };
            foreach (Face[] faces in together)
            {
                if (body == WORLD)
                {
                    var group = new FaceGroup(faces, look, true, light, parent);
                    ofWorld.Add(group);
                    if (look.IsChanging)
                    {
                        changingOfWorld.Add(group);
                    }
                }
                else
                {
                    bodies[body] ??= new BodyStand(level.Map.Bodies[body], body, parent);
                    bodies[body].Add(new FaceGroup(faces, look, false, light, bodies[body].Place));
                }
            }
        }

        private void ShowWorld(ISight sight, bool mayDiffer, LevelCamera camera)
        {
            if (mayDiffer)
            {
                foreach (FaceGroup group in ofWorld)
                {
                    group.LeaveOutUnseen(sight, scratch);
                }
            }

            foreach (FaceGroup group in changingOfWorld)
            {
                group.FollowLook(camera);
            }
        }

        private void ShowBodies(float share, ISight sight, LevelCamera camera)
        {
            Array.Clear(thingOf, 0, thingOf.Length);
            IReadOnlyList<Entity> things = level.Entities;
            for (int index = 0; index < things.Count; index++)
            {
                int body = things[index].Look.Body;
                if (body > WORLD && body < thingOf.Length)
                {
                    thingOf[body] = things[index];
                }
            }

            for (int body = 0; body < bodies.Length; body++)
            {
                bodies[body]?.Show(thingOf[body], share, sight, camera);
            }
        }

        private void ShowLight()
        {
            IReadOnlyList<Face> changed = lightmaps.Update(level.Lights);
            bool isPainted = false;
            for (int index = 0; index < changed.Count; index++)
            {
                isPainted |= light.Paint(lightmaps, changed[index]);
            }

            if (isPainted)
            {
                light.Send();
            }
        }
    }
}
