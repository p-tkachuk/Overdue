using System;
using System.Collections.Generic;
using Overdue.Pictures;
using Overdue.Showing;
using Overdue.Unity.Space;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using MapPlane = System.Numerics.Plane;
using MapTurn = System.Numerics.Quaternion;
using MapVector = System.Numerics.Vector3;
using Quaternion = UnityEngine.Quaternion;
using Vector3 = UnityEngine.Vector3;

namespace Overdue.Unity.Levels
{
    /// <summary>
    /// The camera that the level is seen with. All of its settings but what it draws into are made here.
    /// </summary>
    internal sealed class LevelCamera : IDisposable
    {
        // In meters.
        private const float NEAR = 0.05f;
        private const float FAR = 1000f;

        // The picture that the angle of view is told for, which is 4 wide and 3 high.
        private const float USUAL_WIDTH = 4f;
        private const float USUAL_HEIGHT = 3f;

        // In open space the window shows the usual picture from side to side, and as much less above and below as its
        // shape asks for. One that is wider than this shows more at the sides instead, or too little of the height would
        // be left.
        private const float WIDEST_IN_SPACE = 16f / 9f;

        private const int SIDES = 4;
        private const int UNITY_SIDES = 6;

        // Unity's cameras look along their Z, and an eye with no angles along the map's X.
        private static readonly Quaternion AHEAD = Quaternion.LookRotation(
            MapSpace.ToUnityDirection(MapVector.UnitX), MapSpace.ToUnityDirection(MapVector.UnitZ));

        private readonly Camera camera;
        private readonly MapPlane[] sides = new MapPlane[SIDES];
        private readonly Plane[] unitySides = new Plane[UNITY_SIDES];

        // How far the usual picture reaches to each side, one unit ahead.
        private float usual;

        // What the pipeline has to know besides; null when the camera had it already.
        private readonly UniversalAdditionalCameraData added;

        public LevelCamera(Camera camera)
        {
            this.camera = camera;
            bool hadMore = camera.TryGetComponent(out UniversalAdditionalCameraData more);
            if (!hadMore)
            {
                added = more = camera.gameObject.AddComponent<UniversalAdditionalCameraData>();
            }

            SetUp(camera);
            SetUp(more);
        }

        /// <summary>
        /// The sides of the view in the map, which go through the eye and the edges of the picture. Each keeps what is
        /// in front of it.
        /// </summary>
        public IReadOnlyList<MapPlane> Sides => sides;

        /// <summary>Whether the window shows more at its sides than the usual picture does.</summary>
        public bool IsWide => camera.pixelWidth * USUAL_HEIGHT > camera.pixelHeight * USUAL_WIDTH;

        /// <summary>As <see cref="LevelView.FitsSpace"/> says.</summary>
        public bool FitsSpace { get; set; }

        public ScriptableRenderer Renderer => camera.GetUniversalAdditionalCameraData().scriptableRenderer;

        public void Look(in Eye eye)
        {
            MapTurn turn = MapAngles.ToTurn(eye.Angles);
            camera.transform.SetPositionAndRotation(
                MapSpace.ToUnityPosition(eye.Place), MapSpace.ToUnityRotation(turn) * AHEAD);

            // How far the picture reaches to the side and up, one unit ahead.
            float aspect = camera.aspect;
            usual = Mathf.Tan(eye.FieldOfView * Mathf.Deg2Rad / 2);
            float up = aspect * USUAL_HEIGHT > USUAL_WIDTH ? usual * USUAL_HEIGHT / USUAL_WIDTH : usual / aspect;
            if (FitsSpace && eye.IsInSpace)
            {
                up = Mathf.Min(up, usual / Mathf.Min(aspect, WIDEST_IN_SPACE));
            }

            camera.fieldOfView = Mathf.Atan(up) * 2 * Mathf.Rad2Deg;
            FindSides(eye.Place, turn, up * aspect, up);
            GeometryUtility.CalculateFrustumPlanes(camera, unitySides);
        }

        /// <summary>
        /// Takes a picture of what the eye sees that it looked with last, without what lies over it and without gamma: as
        /// it is on the usual picture, whatever the window's shape is, and squeezed into this size.
        /// </summary>
        public Picture Photograph(int width, int height) => LevelPhotograph.Take(
            camera, Mathf.Atan(usual * USUAL_HEIGHT / USUAL_WIDTH) * 2 * Mathf.Rad2Deg, USUAL_WIDTH / USUAL_HEIGHT,
            width, height);

        /// <summary>Whether something in these bounds can be in the picture. It is said of some that are not.</summary>
        public bool MaySee(in Bounds bounds) => GeometryUtility.TestPlanesAABB(unitySides, bounds);

        public bool Is(Camera other) => camera == other;

        public void Dispose()
        {
            if (added != null)
            {
                CoreUtils.Destroy(added);
            }
        }

        private static void SetUp(Camera camera)
        {
            camera.orthographic = false;
            camera.usePhysicalProperties = false;
            camera.nearClipPlane = NEAR;
            camera.farClipPlane = FAR;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = Color.black;
            camera.allowHDR = false;
            camera.allowMSAA = true;
            camera.useOcclusionCulling = false;
            camera.depthTextureMode = DepthTextureMode.None;

            // By how far away something is, and not by how far ahead.
            camera.transparencySortMode = TransparencySortMode.Perspective;
            camera.ResetAspect();
        }

        private static void SetUp(UniversalAdditionalCameraData more)
        {
            more.renderType = CameraRenderType.Base;
            more.renderPostProcessing = false;
            more.antialiasing = AntialiasingMode.None;
            more.renderShadows = false;
            more.requiresColorOption = CameraOverrideOption.Off;
            more.requiresDepthOption = CameraOverrideOption.Off;
            more.dithering = false;
            more.stopNaN = false;
        }

        private void FindSides(MapVector eye, MapTurn turn, float reachAside, float reachUp)
        {
            MapVector ahead = MapVector.Transform(MapVector.UnitX, turn);
            MapVector left = MapVector.Transform(MapVector.UnitY, turn);
            MapVector up = MapVector.Transform(MapVector.UnitZ, turn);
            sides[0] = Side(ahead * reachAside + left);
            sides[1] = Side(ahead * reachAside - left);
            sides[2] = Side(ahead * reachUp + up);
            sides[3] = Side(ahead * reachUp - up);

            MapPlane Side(MapVector inwards)
            {
                MapVector normal = MapVector.Normalize(inwards);
                return new MapPlane(normal, -MapVector.Dot(normal, eye));
            }
        }
    }
}
