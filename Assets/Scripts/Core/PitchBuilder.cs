using System.Collections.Generic;
using UnityEngine;

namespace Tp1Fc.Core
{
    public class PitchBuilder : MonoBehaviour
    {
        public const float PitchLength = 105f; // Z: -52.5 .. +52.5
        public const float PitchWidth = 68f;   // X: -34.0 .. +34.0

        [Header("Materials")]
        public Material pitchMaterial;
        public Material lineMaterial;
        public Material homeMaterial;
        public Material awayMaterial;
        public Material ballMaterial;

        [Header("Camera Mounts")]
        public Transform overviewCameraMount;
        public Transform povCameraRoot;

        [Header("Runtime Pool References")]
        public List<Transform> homePlayers = new List<Transform>();
        public List<Transform> awayPlayers = new List<Transform>();
        public Transform ballTransform;

        [ContextMenu("Build Pitch And Pool")]
        public void BuildPitchAndPool()
        {
            ClearChildren(transform);

            var pitch = GameObject.CreatePrimitive(PrimitiveType.Cube);
            pitch.name = "PitchGround";
            pitch.transform.SetParent(transform, false);
            pitch.transform.localPosition = new Vector3(0f, -0.05f, 0f);
            pitch.transform.localScale = new Vector3(PitchWidth, 0.1f, PitchLength);
            ApplyMaterial(pitch, pitchMaterial, new Color(0.14f, 0.36f, 0.18f));

            var linesRoot = new GameObject("PitchLines").transform;
            linesRoot.SetParent(transform, false);
            BuildLines(linesRoot);

            var mountsRoot = new GameObject("CameraMounts").transform;
            mountsRoot.SetParent(transform, false);

            var overviewGo = new GameObject("OverviewCameraMount");
            overviewGo.transform.SetParent(mountsRoot, false);
            overviewGo.transform.localPosition = new Vector3(0f, 45f, -38f);
            overviewGo.transform.localRotation = Quaternion.Euler(52f, 0f, 0f);
            overviewCameraMount = overviewGo.transform;

            var povGo = new GameObject("PovCameraRoot");
            povGo.transform.SetParent(mountsRoot, false);
            povCameraRoot = povGo.transform;

            var homeRoot = new GameObject("HomeTeamPool").transform;
            homeRoot.SetParent(transform, false);
            var awayRoot = new GameObject("AwayTeamPool").transform;
            awayRoot.SetParent(transform, false);

            homePlayers = CreateTeamPool(homeRoot, "Home", homeMaterial, new Color(0.92f, 0.94f, 0.98f), -20f, 1f);
            awayPlayers = CreateTeamPool(awayRoot, "Away", awayMaterial, new Color(0.95f, 0.55f, 0.18f), 20f, -1f);

            var ball = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            ball.name = "Ball_0";
            ball.transform.SetParent(transform, false);
            ball.transform.localScale = Vector3.one * 0.22f;
            ball.transform.localPosition = new Vector3(0f, 0.11f, 0f);
            ApplyMaterial(ball, ballMaterial, Color.white);
            ballTransform = ball.transform;
        }

        private List<Transform> CreateTeamPool(
            Transform parent, string prefix, Material mat, Color fallbackColor, float startZ, float zDir)
        {
            var list = new List<Transform>(11);
            for (int i = 0; i < 11; i++)
            {
                var player = new GameObject($"{prefix}_{i + 1:00}");
                player.transform.SetParent(parent, false);

                float laneX = (i - 5) * 4.5f;
                player.transform.localPosition = new Vector3(laneX, 0f, startZ + (i % 3) * 3f * zDir);
                player.transform.localRotation = Quaternion.LookRotation(new Vector3(0f, 0f, zDir));

                var body = GameObject.CreatePrimitive(PrimitiveType.Capsule);
                body.name = "Body";
                body.transform.SetParent(player.transform, false);
                body.transform.localPosition = new Vector3(0f, 0.9f, 0f);
                body.transform.localScale = new Vector3(0.55f, 0.9f, 0.55f);
                ApplyMaterial(body, mat, fallbackColor);

                var dirIndicator = GameObject.CreatePrimitive(PrimitiveType.Cube);
                dirIndicator.name = "FacingIndicator";
                dirIndicator.transform.SetParent(player.transform, false);
                dirIndicator.transform.localPosition = new Vector3(0f, 1.35f, 0.42f);
                dirIndicator.transform.localScale = new Vector3(0.28f, 0.12f, 0.35f);
                ApplyMaterial(dirIndicator, lineMaterial, Color.white);

                var headMount = new GameObject("HeadMount");
                headMount.transform.SetParent(player.transform, false);
                headMount.transform.localPosition = new Vector3(0f, 1.65f, 0.15f);

                list.Add(player.transform);
            }
            return list;
        }

        private void BuildLines(Transform parent)
        {
            float halfL = PitchLength * 0.5f;
            float halfW = PitchWidth * 0.5f;
            float lineThickness = 0.12f;

            CreateLine(parent, "Touchline_Left", new Vector3(-halfW, 0.01f, 0f), new Vector3(lineThickness, 0.02f, PitchLength));
            CreateLine(parent, "Touchline_Right", new Vector3(halfW, 0.01f, 0f), new Vector3(lineThickness, 0.02f, PitchLength));
            CreateLine(parent, "GoalLine_South", new Vector3(0f, 0.01f, -halfL), new Vector3(PitchWidth, 0.02f, lineThickness));
            CreateLine(parent, "GoalLine_North", new Vector3(0f, 0.01f, halfL), new Vector3(PitchWidth, 0.02f, lineThickness));
            CreateLine(parent, "HalfwayLine", new Vector3(0f, 0.01f, 0f), new Vector3(PitchWidth, 0.02f, lineThickness));

            BuildPenaltyBox(parent, "PenaltyBox_South", -1f);
            BuildPenaltyBox(parent, "PenaltyBox_North", 1f);
            BuildCenterCircle(parent, 9.15f, 64);
        }

        private void BuildPenaltyBox(Transform parent, string name, float zSign)
        {
            var boxRoot = new GameObject(name).transform;
            boxRoot.SetParent(parent, false);

            float halfL = PitchLength * 0.5f;
            float t = 0.12f;

            float penDepth = 16.5f;
            float penWidth = 40.32f;
            float penZ = zSign * (halfL - penDepth * 0.5f);
            CreateLine(boxRoot, "Pen_Left", new Vector3(-penWidth * 0.5f, 0.01f, penZ), new Vector3(t, 0.02f, penDepth));
            CreateLine(boxRoot, "Pen_Right", new Vector3(penWidth * 0.5f, 0.01f, penZ), new Vector3(t, 0.02f, penDepth));
            CreateLine(boxRoot, "Pen_Front", new Vector3(0f, 0.01f, zSign * (halfL - penDepth)), new Vector3(penWidth, 0.02f, t));

            float goalDepth = 5.5f;
            float goalWidth = 18.32f;
            float goalZ = zSign * (halfL - goalDepth * 0.5f);
            CreateLine(boxRoot, "GoalArea_Left", new Vector3(-goalWidth * 0.5f, 0.01f, goalZ), new Vector3(t, 0.02f, goalDepth));
            CreateLine(boxRoot, "GoalArea_Right", new Vector3(goalWidth * 0.5f, 0.01f, goalZ), new Vector3(t, 0.02f, goalDepth));
            CreateLine(boxRoot, "GoalArea_Front", new Vector3(0f, 0.01f, zSign * (halfL - goalDepth)), new Vector3(goalWidth, 0.02f, t));
        }

        private void BuildCenterCircle(Transform parent, float radius, int segments)
        {
            var circleRoot = new GameObject("CenterCircle").transform;
            circleRoot.SetParent(parent, false);

            float segLen = (2f * Mathf.PI * radius) / segments;
            for (int i = 0; i < segments; i++)
            {
                float angle = (i / (float)segments) * Mathf.PI * 2f;
                float x = Mathf.Cos(angle) * radius;
                float z = Mathf.Sin(angle) * radius;

                var seg = CreateLine(circleRoot, $"Seg_{i}", new Vector3(x, 0.01f, z), new Vector3(0.12f, 0.02f, segLen * 1.05f));
                seg.transform.localRotation = Quaternion.Euler(0f, -angle * Mathf.Rad2Deg, 0f);
            }
        }

        private GameObject CreateLine(Transform parent, string name, Vector3 localPos, Vector3 scale)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = scale;
            ApplyMaterial(go, lineMaterial, Color.white);
            return go;
        }

        private static void ApplyMaterial(GameObject target, Material mat, Color fallbackColor)
        {
            var renderer = target.GetComponent<MeshRenderer>();
            if (renderer == null) return;

            if (mat != null)
            {
                renderer.sharedMaterial = mat;
            }
            else
            {
                renderer.sharedMaterial.color = fallbackColor;
            }
        }

        private static void ClearChildren(Transform parent)
        {
            for (int i = parent.childCount - 1; i >= 0; i--)
            {
                var child = parent.GetChild(i).gameObject;
                if (Application.isPlaying) Destroy(child);
                else DestroyImmediate(child);
            }
        }
    }
}
