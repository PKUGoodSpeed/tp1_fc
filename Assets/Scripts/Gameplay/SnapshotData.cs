using System;
using System.Collections.Generic;
using UnityEngine;

namespace Tp1Fc.Gameplay
{
    /// <summary>
    /// Root container for a snapshot pack JSON file stored in StreamingAssets.
    /// </summary>
    [Serializable]
    public class SnapshotPack
    {
        public string packId;
        public string title;
        public List<SnapshotScenario> scenarios = new List<SnapshotScenario>();
    }

    /// <summary>
    /// Single frozen football moment presented to the player.
    /// Coordinates follow the 105m x 68m pitch convention (Z: -52.5..+52.5, X: -34..+34).
    /// </summary>
    [Serializable]
    public class SnapshotScenario
    {
        public string id;
        public string title;
        public string context;
        public float difficulty = 1.0f;
        public int activePovHomeIndex = 5;
        public Vector3Data ballPosition = new Vector3Data();
        public List<PlayerSnapshot> homePlayers = new List<PlayerSnapshot>();
        public List<PlayerSnapshot> awayPlayers = new List<PlayerSnapshot>();
        public List<DecisionOption> options = new List<DecisionOption>();
    }

    [Serializable]
    public class PlayerSnapshot
    {
        public int slotIndex;
        public Vector3Data position = new Vector3Data();
        public float yawDeg;
        public float scanImportance; // 0..1 weight used later by ScanDetector (M1-07)
    }

    [Serializable]
    public class DecisionOption
    {
        public string id;
        public string label;
        public string touchFoot;   // e.g. "Left", "Right", "Any"
        public string actionType;  // e.g. "Pass", "Turn", "Clear"
        public string riskLevel;   // e.g. "Low", "Medium", "High"
        public float decisionScore; // 0..100 base score
        public string explanation;
    }

    [Serializable]
    public class Vector3Data
    {
        public float x;
        public float y;
        public float z;

        public Vector3 ToVector3() => new Vector3(x, y, z);
    }
}
