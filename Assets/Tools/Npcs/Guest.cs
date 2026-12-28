using System;
using System.Collections.Generic;
using System.Numerics;
using Overdue.Levels;
using Overdue.Models;
using Overdue.Play;

namespace Overdue.Tools.Npcs
{
    /// <summary>
    /// Who stands in the viewer's room now: somebody or something of the game's table, in the middle, with the floor
    /// of its box on the floor. It neither walks nor falls.
    /// </summary>
    internal sealed class Guest
    {
        private const string CLASS = "classname";
        private const char BEFORE_LOOK = '!';
        private const int CORNERS = 8;

        private const float LAMP = 0.45f;

        // As the guest stands at first: in front, to the left and above.
        private static readonly Vector3 TO_LAMP = Vector3.Normalize(new Vector3(1f, 0.5f, 1f));

        private readonly Level room;

        private Guest(Level room, Entity entity, IModel model)
        {
            this.room = room;
            Entity = entity;
            Model = model;
        }

        public Entity Entity { get; }

        public IModel Model { get; }

        /// <summary>Brings in one of a class.</summary>
        /// <param name="look">The name of the look to have; null for the one that the class has.</param>
        /// <param name="yaw">How the guest is turned, in degrees.</param>
        /// <returns>Null when there is no model of it that can be read.</returns>
        public static Guest Bring(Parts parts, Level room, EntityKind kind, string look, float yaw)
        {
            string path = parts.ModelFiles.Name(kind.Model).Path;
            IModel model = parts.Models.Get(path);
            var words = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase) { [CLASS] = kind.Name };
            Entity entity = model == null ? null : parts.Levels.Make(
                room, words, new Vector3(0f, 0f, -kind.Lowest.Z), new Vector3(0f, yaw, 0f));
            if (entity == null)
            {
                return null;
            }

            entity.Take(Driver.Still);
            entity.Look.Lighting = new Lighting(
                Lighting.BY_MAP, Vector3.Zero, new Lamp(new Vector3(LAMP), TO_LAMP));
            if (look != null)
            {
                entity.Look.Model = path + BEFORE_LOOK + look;
            }

            foreach (Sequence sequence in model.Sequences)
            {
                if (sequence.Name == entity.Animation.Own)
                {
                    entity.Look.Moment = new Moment(sequence.First);
                }
            }

            return new Guest(room, entity, model);
        }

        public void Leave() => room.Remove(Entity);

        public void Turn(float yaw) => Entity.PutAt(Entity.Place, new Vector3(0f, yaw, 0f));

        /// <summary>The box around the model as it is seen now, in the room.</summary>
        public Box Bounds()
        {
            Look look = Entity.Look;
            Box box = Model.BoxOf(look.Moment.Frame);
            Standing standing = Model.Stand(
                new Stance(Entity.Place, Entity.Angles, look.Scale, look.Offset, look.ScalesWhole), look.Moment);
            var lowest = new Vector3(float.PositiveInfinity);
            var highest = new Vector3(float.NegativeInfinity);
            for (int corner = 0; corner < CORNERS; corner++)
            {
                Vector3 place = standing.InMap(new Vector3(
                    (corner & 1) == 0 ? box.Lowest.X : box.Highest.X,
                    (corner & 2) == 0 ? box.Lowest.Y : box.Highest.Y,
                    (corner & 4) == 0 ? box.Lowest.Z : box.Highest.Z));
                lowest = Vector3.Min(lowest, place);
                highest = Vector3.Max(highest, place);
            }

            return new Box(lowest, highest);
        }
    }
}
