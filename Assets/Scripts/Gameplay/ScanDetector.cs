using System;
using System.Collections.Generic;
using UnityEngine;
using Tp1Fc.Core;

namespace Tp1Fc.Gameplay
{
    [Serializable]
    public class ScanTargetState
    {
        public bool isHome;
        public int slotIndex;
        public float importance;
        public float dwellSeconds;
        public bool detected;
    }

    /// <summary>
    /// Silently tracks shoulder-check scans during the Inspecting phase.
    /// A target counts as scanned when it stays within horizontal FOV +-halfAngleDeg
    /// for at least minDwellSeconds.
    /// </summary>
    public class ScanDetector : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private Camera povCamera;
        [SerializeField] private EntityPoolManager poolManager;

        [Header("Detection Rules")]
        [SerializeField] private float halfAngleDeg = 30f;
        [SerializeField] private float minDwellSeconds = 0.15f;
        [SerializeField] private float minImportanceThreshold = 0.05f;
        [SerializeField] private float targetHeightOffset = 1.2f;

        private readonly List<ScanTargetState> _targets = new List<ScanTargetState>();
        private bool _isScanning;

        public IReadOnlyList<ScanTargetState> Targets => _targets;
        public bool IsScanning => _isScanning;

        private void Awake()
        {
            if (povCamera == null)
            {
                povCamera = Camera.main;
            }
        }

        public void BeginScan(SnapshotScenario scenario)
        {
            _targets.Clear();
            _isScanning = scenario != null;

            if (!_isScanning) return;

            AddTargets(scenario.homePlayers, isHome: true);
            AddTargets(scenario.awayPlayers, isHome: false);
        }

        public void StopScan()
        {
            _isScanning = false;
        }

        private void AddTargets(List<PlayerSnapshot> players, bool isHome)
        {
            if (players == null) return;

            foreach (var p in players)
            {
                if (p.scanImportance < minImportanceThreshold) continue;

                _targets.Add(new ScanTargetState
                {
                    isHome = isHome,
                    slotIndex = p.slotIndex,
                    importance = p.scanImportance,
                    dwellSeconds = 0f,
                    detected = false
                });
            }
        }

        private void Update()
        {
            if (!_isScanning || povCamera == null || poolManager == null || _targets.Count == 0)
            {
                return;
            }

            Vector3 camPos = povCamera.transform.position;
            Vector3 camForwardFlat = Vector3.ProjectOnPlane(povCamera.transform.forward, Vector3.up);
            if (camForwardFlat.sqrMagnitude < 0.0001f) return;
            camForwardFlat.Normalize();

            foreach (var target in _targets)
            {
                Transform playerTf = ResolvePlayerTransform(target.isHome, target.slotIndex);
                if (playerTf == null) continue;

                Vector3 targetPos = playerTf.position + Vector3.up * targetHeightOffset;
                Vector3 toTargetFlat = Vector3.ProjectOnPlane(targetPos - camPos, Vector3.up);
                if (toTargetFlat.sqrMagnitude < 0.0001f) continue;
                toTargetFlat.Normalize();

                float angleDeg = Vector3.Angle(camForwardFlat, toTargetFlat);
                if (angleDeg <= halfAngleDeg)
                {
                    target.dwellSeconds += Time.deltaTime;
                    if (!target.detected && target.dwellSeconds >= minDwellSeconds)
                    {
                        target.detected = true;
                        Debug.Log($"[ScanDetector] Detected {(target.isHome ? "Home" : "Away")} slot {target.slotIndex} (importance={target.importance:F2}, angle={angleDeg:F1}deg).");
                    }
                }
            }
        }

        private Transform ResolvePlayerTransform(bool isHome, int slotIndex)
        {
            if (poolManager == null || slotIndex < 0) return null;

            string poolName = isHome ? "HomeTeamPool" : "AwayTeamPool";
            Transform poolRoot = poolManager.transform.Find(poolName);
            if (poolRoot != null && slotIndex < poolRoot.childCount)
            {
                return poolRoot.GetChild(slotIndex);
            }

            return null;
        }

        /// <summary>
        /// Returns weighted scan coverage in [0, 100].
        /// If a scenario has no weighted scan targets, returns 100.
        /// </summary>
        public float ComputeScanScore()
        {
            if (_targets.Count == 0) return 100f;

            float totalWeight = 0f;
            float detectedWeight = 0f;

            foreach (var t in _targets)
            {
                totalWeight += t.importance;
                if (t.detected)
                {
                    detectedWeight += t.importance;
                }
            }

            if (totalWeight <= 0.0001f) return 100f;
            return Mathf.Clamp01(detectedWeight / totalWeight) * 100f;
        }
    }
}
