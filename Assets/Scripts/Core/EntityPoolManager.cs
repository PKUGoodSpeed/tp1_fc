using System.Collections.Generic;
using UnityEngine;

namespace Tp1Fc.Core
{
    public class EntityPoolManager : MonoBehaviour
    {
        [SerializeField] private PitchBuilder pitchBuilder;

        public Transform OverviewCameraMount => pitchBuilder != null ? pitchBuilder.overviewCameraMount : null;
        public Transform PovCameraRoot => pitchBuilder != null ? pitchBuilder.povCameraRoot : null;

        public void ApplySnapshot(
            IReadOnlyList<(Vector3 pos, float yawDeg)> homeStates,
            IReadOnlyList<(Vector3 pos, float yawDeg)> awayStates,
            Vector3 ballPos,
            int activePovHomeIndex)
        {
            ApplyTeam(pitchBuilder.homePlayers, homeStates);
            ApplyTeam(pitchBuilder.awayPlayers, awayStates);

            if (pitchBuilder.ballTransform != null)
            {
                pitchBuilder.ballTransform.position = ballPos;
            }

            BindPovCamera(activePovHomeIndex);
        }

        public void BindPovCamera(int homeIndex)
        {
            if (pitchBuilder == null || pitchBuilder.povCameraRoot == null) return;
            if (homeIndex < 0 || homeIndex >= pitchBuilder.homePlayers.Count) return;

            var headMount = pitchBuilder.homePlayers[homeIndex].Find("HeadMount");
            if (headMount == null) return;

            pitchBuilder.povCameraRoot.SetParent(headMount, false);
            pitchBuilder.povCameraRoot.localPosition = Vector3.zero;
            pitchBuilder.povCameraRoot.localRotation = Quaternion.identity;
        }

        private static void ApplyTeam(List<Transform> pool, IReadOnlyList<(Vector3 pos, float yawDeg)> states)
        {
            if (pool == null || states == null) return;
            int count = Mathf.Min(pool.Count, states.Count);
            for (int i = 0; i < count; i++)
            {
                var t = pool[i];
                t.position = states[i].pos;
                t.rotation = Quaternion.Euler(0f, states[i].yawDeg, 0f);
            }
        }
    }
}
