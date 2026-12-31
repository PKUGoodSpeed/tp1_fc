using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using Tp1Fc.Core;
using Tp1Fc.InputSystem;

namespace Tp1Fc.Gameplay
{
    public enum GamePhase
    {
        Inspecting,
        Feedback,
        Summary
    }

    /// <summary>
    /// Data-driven snapshot loader and 3-state game loop (Inspecting -> Feedback -> Summary).
    /// Uses a lightweight OnGUI overlay for M1-06 verification before M2 UI polish.
    /// </summary>
    public class SnapshotGameManager : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private EntityPoolManager poolManager;
        [SerializeField] private MonoBehaviour inputSource; // Must implement IGameInput
        [SerializeField] private ScanDetector scanDetector;

        [Header("Pack Settings")]
        [SerializeField] private string packFileName = "sample_pack.json";

        [SerializeField] private bool showLegacyOnGui = false;

        public GamePhase CurrentPhase { get; private set; } = GamePhase.Inspecting;
        public SnapshotPack LoadedPack { get; private set; }
        public int CurrentIndex { get; private set; }
        public ScenarioScoreBreakdown LastBreakdown => _lastBreakdown;
        public RadarSummary RadarSummary => _radarSummary;

        private IGameInput _input;
        private DecisionOption _selectedOption;
        private readonly List<float> _scenarioScores = new List<float>();
        private float _inspectStartTime;
        private float _lastScanScore;
        private readonly List<ScenarioScoreBreakdown> _breakdowns = new List<ScenarioScoreBreakdown>();
        private ScenarioScoreBreakdown _lastBreakdown;
        private RadarSummary _radarSummary;

        private void Awake()
        {
            _input = inputSource as IGameInput;
            if (_input == null && inputSource != null)
            {
                Debug.LogError("[SnapshotGameManager] Assigned inputSource does not implement IGameInput.");
            }
        }

        private void Start()
        {
            LoadPackFromStreamingAssets(packFileName);
            if (LoadedPack != null && LoadedPack.scenarios.Count > 0)
            {
                StartPack();
            }
        }

        private void Update()
        {
            if (LoadedPack == null || LoadedPack.scenarios.Count == 0 || _input == null) return;

            if (CurrentPhase == GamePhase.Inspecting)
            {
                int selected = _input.GetSelectedOptionIndex();
                var scenario = CurrentScenario;
                if (selected >= 0 && selected < scenario.options.Count)
                {
                    SelectOption(selected);
                }
            }
            else if (CurrentPhase == GamePhase.Feedback && _input.IsConfirmPressed())
            {
                NextScenario();
            }
            else if (CurrentPhase == GamePhase.Summary && _input.IsConfirmPressed())
            {
                StartPack();
            }
        }

        public SnapshotScenario CurrentScenario =>
            (LoadedPack != null && CurrentIndex >= 0 && CurrentIndex < LoadedPack.scenarios.Count)
                ? LoadedPack.scenarios[CurrentIndex]
                : null;

        public void LoadPackFromStreamingAssets(string fileName)
        {
            string fullPath = Path.Combine(Application.streamingAssetsPath, "Snapshots", fileName);
            if (!File.Exists(fullPath))
            {
                Debug.LogError($"[SnapshotGameManager] Pack file not found: {fullPath}");
                return;
            }

            try
            {
                string json = File.ReadAllText(fullPath);
                LoadedPack = JsonUtility.FromJson<SnapshotPack>(json);
                Debug.Log($"[SnapshotGameManager] Loaded pack '{LoadedPack.title}' ({LoadedPack.scenarios.Count} scenarios).");
            }
            catch (Exception ex)
            {
                Debug.LogError($"[SnapshotGameManager] Failed to parse JSON: {ex.Message}");
            }
        }

        public void StartPack()
        {
            CurrentIndex = 0;
            _scenarioScores.Clear();
            _breakdowns.Clear();
            LoadScenario(CurrentIndex);
        }

        public void LoadScenario(int index)
        {
            CurrentIndex = index;
            _selectedOption = null;
            CurrentPhase = GamePhase.Inspecting;
            _inspectStartTime = Time.time;

            if (_input != null) _input.InputEnabled = true;

            var scenario = CurrentScenario;
            if (scenario == null || poolManager == null) return;

            var homeStates = BuildTeamStates(scenario.homePlayers, 11);
            var awayStates = BuildTeamStates(scenario.awayPlayers, 11);

            poolManager.ApplySnapshot(
                homeStates,
                awayStates,
                scenario.ballPosition.ToVector3(),
                scenario.activePovHomeIndex);

            if (scanDetector != null)
            {
                scanDetector.BeginScan(scenario);
            }

            Debug.Log($"[SnapshotGameManager] Inspecting [{index + 1}/{LoadedPack.scenarios.Count}]: {scenario.title}");
        }

        public void SelectOption(int optionIndex)
        {
            var scenario = CurrentScenario;
            if (scenario == null || optionIndex < 0 || optionIndex >= scenario.options.Count) return;

            _selectedOption = scenario.options[optionIndex];
            _scenarioScores.Add(_selectedOption.decisionScore);
            if (scanDetector != null)
            {
                scanDetector.StopScan();
                _lastScanScore = scanDetector.ComputeScanScore();
            }
            else
            {
                _lastScanScore = 100f;
            }

            float elapsed = Time.time - _inspectStartTime;
            float difficulty = scenario.difficulty > 0f ? scenario.difficulty : 1f;
            _lastBreakdown = ScoreAggregator.EvaluateScenario(
                scenario.id,
                difficulty,
                _lastScanScore,
                _selectedOption.decisionScore,
                elapsed);
            _breakdowns.Add(_lastBreakdown);

            CurrentPhase = GamePhase.Feedback;

            Debug.Log($"[SnapshotGameManager] Feedback: '{_selectedOption.label}' | Score: {_selectedOption.decisionScore:F0} | Time: {elapsed:F2}s");
        }

        public void NextScenario()
        {
            if (CurrentIndex + 1 < LoadedPack.scenarios.Count)
            {
                LoadScenario(CurrentIndex + 1);
            }
            else
            {
                CurrentPhase = GamePhase.Summary;
                _radarSummary = ScoreAggregator.AggregateSession(_breakdowns);
                Debug.Log($"[SnapshotGameManager] Radar Summary | Scan: {_radarSummary.scanScore:F1} | Decision: {_radarSummary.decisionScore:F1} | Tempo: {_radarSummary.tempoScore:F1} | Overall: {_radarSummary.overallScore:F1}");
                if (_input != null) _input.InputEnabled = false;
                Debug.Log($"[SnapshotGameManager] Summary reached. Average decision score: {GetAverageScore():F1}");
            }
        }

        private float GetAverageScore()
        {
            if (_scenarioScores.Count == 0) return 0f;
            float sum = 0f;
            foreach (float s in _scenarioScores) sum += s;
            return sum / _scenarioScores.Count;
        }

        private static List<(Vector3 pos, float yawDeg)> BuildTeamStates(List<PlayerSnapshot> source, int poolSize)
        {
            var list = new List<(Vector3 pos, float yawDeg)>(poolSize);
            for (int i = 0; i < poolSize; i++)
            {
                list.Add((new Vector3(-30f + i * 2f, 0f, -50f), 0f)); // Default bench fallback
            }

            if (source == null) return list;
            foreach (var p in source)
            {
                if (p.slotIndex >= 0 && p.slotIndex < poolSize)
                {
                    list[p.slotIndex] = (p.position.ToVector3(), p.yawDeg);
                }
            }
            return list;
        }

        private void OnGUI()
        {
            if (!showLegacyOnGui) return;
            if (LoadedPack == null || LoadedPack.scenarios.Count == 0) return;

            GUI.Box(new Rect(16, 16, 460, 260), $"T+1 FC — {LoadedPack.title} ({CurrentPhase})");

            if (CurrentPhase == GamePhase.Inspecting && CurrentScenario != null)
            {
                GUI.Label(new Rect(28, 44, 436, 40), $"[{CurrentIndex + 1}/{LoadedPack.scenarios.Count}] {CurrentScenario.title}\n{CurrentScenario.context}");

                for (int i = 0; i < CurrentScenario.options.Count; i++)
                {
                    var opt = CurrentScenario.options[i];
                    string text = $"{i + 1}. {opt.label} ({opt.touchFoot} | {opt.riskLevel} Risk)";
                    if (GUI.Button(new Rect(28, 92 + i * 38, 436, 32), text))
                    {
                        SelectOption(i);
                    }
                }
            }
            else if (CurrentPhase == GamePhase.Feedback && _selectedOption != null)
            {
                string penaltyNote = _lastBreakdown.blindPassPenaltyApplied ? " (Blind-Pass Penalty)" : "";
                string feedbackText =
                    $"Selected: {_selectedOption.label}\n" +
                    $"Total Score: {_lastBreakdown.totalScore:F1} / 100\n" +
                    $"Scan (30%): {_lastBreakdown.scanScore:F0} | Decision (55%): {_lastBreakdown.decisionScore:F0}{penaltyNote} | Tempo (15%): {_lastBreakdown.tempoScore:F0} ({_lastBreakdown.responseSeconds:F2}s)\n\n" +
                    $"Analysis:\n{_selectedOption.explanation}";

                GUI.Label(new Rect(28, 48, 436, 155), feedbackText);

                string btnText = (CurrentIndex + 1 < LoadedPack.scenarios.Count) ? "Next Scenario" : "View Summary";
                if (GUI.Button(new Rect(28, 214, 180, 36), btnText))
                {
                    NextScenario();
                }
            }
            else if (CurrentPhase == GamePhase.Summary)
            {
                string summaryText =
                    $"Pack Complete! ({_radarSummary.scenarioCount} scenarios)\n\n" +
                    $"Normalized Overall IQ: {_radarSummary.overallScore:F1} / 100\n" +
                    $"- Scan Radar: {_radarSummary.scanScore:F1}\n" +
                    $"- Decision Radar: {_radarSummary.decisionScore:F1}\n" +
                    $"- Tempo Radar: {_radarSummary.tempoScore:F1}";

                GUI.Label(new Rect(28, 52, 436, 130), summaryText);

                if (GUI.Button(new Rect(28, 200, 180, 36), "Restart Pack"))
                {
                    StartPack();
                }
            }
        }
    }
}
