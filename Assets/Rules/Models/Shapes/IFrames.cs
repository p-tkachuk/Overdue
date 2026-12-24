using System;
using System.Numerics;

namespace Overdue.Models
{
    /// <summary>
    /// What moves a model's places from frame to frame. A frame that there is not counts as the first one.
    /// </summary>
    internal interface IFrames
    {
        int Count { get; }

        int PlaceCount { get; }

        /// <param name="normals">Empty when nobody needs them.</param>
        void Pose(Moment moment, Span<Vector3> places, Span<Vector3> normals);

        /// <summary>One of the places that <see cref="Pose"/> gives.</summary>
        Vector3 PlaceAt(int place, Moment moment);

        Box BoxOf(int frame);

        /// <summary>Where the model is in the map. The frames say about which place it is scaled.</summary>
        Standing Stand(in Stance stance, Moment moment);
    }
}
