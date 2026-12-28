using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Overdue.Levels;
using Overdue.Maps;

namespace Overdue.Tools.Inspection
{
    /// <summary>Makes the items of one level out of its record and of what its map writes.</summary>
    internal sealed class ItemWriter
    {
        private const string PASSAGE_LOW = "mins";
        private const string PASSAGE_HIGH = "maxs";
        private static readonly IReadOnlyList<string> AXES = new[] { "x", "y", "z" };

        private readonly Level level;
        private readonly ILevels levels;
        private readonly IKinds kinds;
        private readonly ItemWords text;

        // Those of which something can be seen, and those that are fog.
        private readonly HashSet<int> drawn;
        private readonly HashSet<int> fogs;

        // Has those who are not there, so that nothing of the level that is played changes.
        private readonly Level aside;

        public ItemWriter(Level level, ILevels levels, IKinds kinds)
        {
            this.level = level;
            this.levels = levels;
            this.kinds = kinds;
            text = new ItemWords(level);
            drawn = new HashSet<int>(level.Map.Faces.Select(face => face.Body));
            fogs = new HashSet<int>(level.Map.Fogs.Select(fog => fog.Body));
            aside = new Level(level.Map) { Lamp = level.Lamp, Weather = level.Weather };
        }

        /// <summary>That of an entity; null for the world.</summary>
        public SceneItem Of(Entity entity)
        {
            if (entity.Words.ClassName() == ItemGroups.WORLD)
            {
                return null;
            }

            if (entity.Look.Body > 0)
            {
                return OfBody(entity.Words, entity.Look.Body, entity);
            }

            return entity.Kind?.Model != null ? OfModel(entity, true) : OfPlace(entity.Words, entity);
        }

        /// <summary>That of a thing which is not there; null for one that says nothing about the level.</summary>
        public SceneItem OfAbsent(IReadOnlyDictionary<string, string> thing)
        {
            string name = thing.ClassName();
            if (name.Length == 0 || name == ItemGroups.WORLD || name == ItemGroups.EDITORS_GROUP)
            {
                return null;
            }

            int body = thing.Body();
            if (body > 0 && body < level.Map.Bodies.Count)
            {
                return OfBody(thing, body, null);
            }

            if (kinds.Find(name)?.Model != null)
            {
                Entity made = levels.Make(
                    aside, thing, thing.Three(MapWords.PLACE), thing.Turned(), level.Space);
                if (made != null)
                {
                    return OfModel(made, false);
                }
            }

            return OfPlace(thing, null);
        }

        private SceneItem OfModel(Entity entity, bool isThere)
        {
            SceneCategory group = ItemGroups.OfKind(entity.Kind);
            string why = ItemGroups.WhyInteractive(group, entity.Words.ClassName(), text.UseOf(entity.Words));
            return new SceneItem(
                isThere ? group : SceneCategory.AbsentAtStart, ItemForm.Model, text.TitleOfModel(entity, group, isThere),
                () => text.OfModel(entity, group, isThere, why), entity, isThere)
            {
                IsDrawn = isThere,
                IsProbablyInteractive = why != null,
            };
        }

        /// <param name="entity">Null for one that is not there.</param>
        private SceneItem OfBody(IReadOnlyDictionary<string, string> words, int body, Entity entity)
        {
            string name = words.ClassName();
            bool isFog = fogs.Contains(body);
            string use = text.UseOf(words);
            SceneCategory group = ItemGroups.OfBody(
                name, drawn.Contains(body) || isFog, use != null, entity == null || entity.Stops != Stops.Nothing);
            string why = ItemGroups.WhyInteractive(group, name, use);
            bool isDrawn = entity != null
                && group is SceneCategory.Door or SceneCategory.MovingPart or SceneCategory.MapPart;

            // One that is not there has no faces in the picture, so its shape is shown.
            bool hasFaces = isDrawn && !isFog;
            return new SceneItem(
                entity == null ? SceneCategory.AbsentAtStart : group, hasFaces ? ItemForm.Body : ItemForm.Volume,
                text.TitleOfBody(words, group, entity != null), () => text.OfBody(words, group, entity, why), entity,
                entity != null)
            {
                IsDrawn = isDrawn,
                OfMap = words,
                IsProbablyInteractive = why != null,
                Faces = hasFaces ? Array.Empty<Vector3[]>() : FacesOf(body, isFog),
                ExitMap = ExitOf(words, MapWords.EXIT_MAP),
                ExitStart = ExitOf(words, MapWords.TARGET),
            };
        }

        /// <param name="entity">Null for one that is not there.</param>
        private SceneItem OfPlace(IReadOnlyDictionary<string, string> words, Entity entity)
        {
            string name = words.ClassName();
            SceneCategory group = name switch
            {
                ItemGroups.LIGHT => SceneCategory.Light,
                ItemGroups.SPEAKER => SceneCategory.Sound,
                ItemGroups.EXIT => SceneCategory.ExitZone,
                ItemGroups.LIFT_ZONE => SceneCategory.TriggerZone,
                _ => SceneCategory.Marker,
            };
            IReadOnlyList<Vector3[]> faces = name switch
            {
                ItemGroups.PASSAGE => BoxOf(PassageCorner(words, PASSAGE_LOW), PassageCorner(words, PASSAGE_HIGH)),
                ItemGroups.LIFT_ZONE when entity != null => BoxOf(entity.Lowest, entity.Highest),
                _ => Array.Empty<Vector3[]>(),
            };
            if (faces.Count == 0 && entity == null && !words.Has(MapWords.PLACE))
            {
                return null;
            }

            string why = ItemGroups.WhyInteractive(group, name, text.UseOf(words));
            return new SceneItem(
                group, faces.Count > 0 ? ItemForm.Volume : ItemForm.Point, text.TitleOfPlace(words, group),
                () => text.OfPlace(words, group, entity, why), entity, entity != null)
            {
                IsProbablyInteractive = why != null,
                Faces = faces,
                OfMap = words,
                Place = words.Three(MapWords.PLACE),
                ExitMap = ExitOf(words, MapWords.EXIT_MAP),
                ExitStart = ExitOf(words, MapWords.TARGET),
            };
        }

        private static string ExitOf(IReadOnlyDictionary<string, string> words, string key) =>
            words.ClassName() == ItemGroups.EXIT && words.Has(key) ? words.Text(key).Trim() : null;

        // The faces of its solids, which close it. Where a map has none, those that it keeps for drawing.
        private IReadOnlyList<Vector3[]> FacesOf(int body, bool isFog)
        {
            Vector3[][] ofSolids = level.Map.Bodies[body].Solids.SelectMany(SolidFaces.Of).ToArray();
            if (isFog || ofSolids.Length == 0)
            {
                Vector3[][] shown = isFog ? FogFaces(body) : DrawnFaces(body);
                Body box = level.Map.Bodies[body];
                return shown.Length > 0 ? shown : BoxOf(box.Lowest, box.Highest);
            }

            return ofSolids;
        }

        private Vector3[][] DrawnFaces(int body) => level.Map.Faces.Where(face => face.Body == body)
            .SelectMany(face => Triangles(face.Triangles, corner => face.Corners[corner].Place)).ToArray();

        private Vector3[][] FogFaces(int body) => level.Map.Fogs.Where(fog => fog.Body == body)
            .SelectMany(fog => Triangles(fog.Triangles, corner => fog.Corners[corner].Place)).ToArray();

        private static IEnumerable<Vector3[]> Triangles(IReadOnlyList<int> corners, Func<int, Vector3> placeOf)
        {
            for (int first = 0; first + 2 < corners.Count; first += 3)
            {
                yield return new[]
                {
                    placeOf(corners[first]), placeOf(corners[first + 1]), placeOf(corners[first + 2]),
                };
            }
        }

        // A passage has its box in six words of its own.
        private static Vector3 PassageCorner(IReadOnlyDictionary<string, string> words, string corner)
        {
            float[] at = AXES.Select(axis => words.Number(corner + axis)).ToArray();
            return new Vector3(at[0], at[1], at[2]);
        }

        private static IReadOnlyList<Vector3[]> BoxOf(Vector3 one, Vector3 other) => one == other
            ? Array.Empty<Vector3[]>()
            : InspectionShapes.BoxFaces(
                InspectionShapes.BoxCorners(Vector3.Min(one, other), Vector3.Max(one, other)));
    }
}
