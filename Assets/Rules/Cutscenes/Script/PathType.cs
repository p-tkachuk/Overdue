namespace Overdue.Cutscenes
{
    /// <summary>What a path drives, by the number the file writes for a path's and a node's type.</summary>
    internal enum PathType
    {
        Place = 2,
        Roll = 3,
        Orders = 4,

        /// <summary>Whom an actor looks at, or for the scene, which actor is the camera.</summary>
        Choice = 6,
        AngleOfView = 7,
        Size = 8,
    }
}
