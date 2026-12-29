using System;
using System.Collections.Generic;
using UnityEngine;

namespace Tp1Fc.Gameplay
{
    [Serializable]
    public struct ScenarioScoreBreakdown
    {
        public string scenarioId;
        public float difficulty;
        public float scanScore;        // 0-100
        public float rawDecisionScore; // 0-100
        public float decisionScore;    // 0-100 (after blind-pass penalty)
        public float tempoScore;       // 0-100
        public float totalScore;       // 0-100
        public float responseSeconds;
        public bool blindPassPenaltyApplied;
    }

    [Serializable]
    public struct RadarSummary
    {
        public int scenarioCount;
        public float totalWeight;
        public float scanScore;        // 0-100 weighted by difficulty
        public float decisionScore;    // 0-100 weighted by difficulty
        public float tempoScore;       // 0-100 weighted by difficulty
        public float overallScore;     // 0-100 weighted by difficulty
    }

    /// <summary>
    /// Normalized aggregation scoring engine for T+1 FC.
    /// Single scenario: Scan (30%) + Decision (55%, with blind-pass penalty) + Tempo (15%).
    /// Session summary: Difficulty-weighted normalized aggregation in [0, 100] with 3D radar metrics.
    /// </summary>
    public static class ScoreAggregator
    {
        public const float WeightScan = 0.30f;
        public const float WeightDecision = 0.55f;
        public const float WeightTempo = 0.15f;

        // If scan score falls below this threshold, decision score incurs a blind-pass multiplier penalty.
        public const float BlindPassScanThreshold = 50f;
        public const float BlindPassMaxPenaltyFactor = 0.30f; // Up to 30% reduction at 0 scan score

        // Tempo curve thresholds in seconds.
        public const float IdealTempoSeconds = 2.5f;
        public const float MaxTempoSeconds = 12.0f;
        public const float MinTempoScore = 20f;

        public static float ComputeTempoScore(float responseSeconds)
        {
            if (responseSeconds <= IdealTempoSeconds) return 100f;
            if (responseSeconds >= MaxTempoSeconds) return MinTempoScore;

            float t = (responseSeconds - IdealTempoSeconds) / (MaxTempoSeconds - IdealTempoSeconds);
            return Mathf.Lerp(100f, MinTempoScore, t);
        }

        public static ScenarioScoreBreakdown EvaluateScenario(
            string scenarioId,
            float difficulty,
            float scanScore,
            float rawDecisionScore,
            float responseSeconds)
        {
            float safeDifficulty = Mathf.Max(0.1f, difficulty);
            float clampedScan = Mathf.Clamp(scanScore, 0f, 100f);
            float clampedRawDecision = Mathf.Clamp(rawDecisionScore, 0f, 100f);

            bool applyBlindPenalty = clampedScan < BlindPassScanThreshold;
            float adjustedDecision = clampedRawDecision;

            if (applyBlindPenalty)
            {
                float deficitRatio = 1f - (clampedScan / BlindPassScanThreshold);
                float penaltyFactor = deficitRatio * BlindPassMaxPenaltyFactor;
                adjustedDecision = clampedRawDecision * (1f - penaltyFactor);
            }

            float tempoScore = ComputeTempoScore(responseSeconds);
            float totalScore =
                clampedScan * WeightScan +
                adjustedDecision * WeightDecision +
                tempoScore * WeightTempo;

            return new ScenarioScoreBreakdown
            {
                scenarioId = scenarioId,
                difficulty = safeDifficulty,
                scanScore = clampedScan,
                rawDecisionScore = clampedRawDecision,
                decisionScore = adjustedDecision,
                tempoScore = tempoScore,
                totalScore = Mathf.Clamp(totalScore, 0f, 100f),
                responseSeconds = Mathf.Max(0f, responseSeconds),
                blindPassPenaltyApplied = applyBlindPenalty
            };
        }

        public static RadarSummary AggregateSession(IReadOnlyList<ScenarioScoreBreakdown> results)
        {
            if (results == null || results.Count == 0)
            {
                return default;
            }

            float weightSum = 0f;
            float scanWeighted = 0f;
            float decisionWeighted = 0f;
            float tempoWeighted = 0f;
            float overallWeighted = 0f;

            for (int i = 0; i < results.Count; i++)
            {
                var r = results[i];
                float w = Mathf.Max(0.1f, r.difficulty);
                weightSum += w;
                scanWeighted += r.scanScore * w;
                decisionWeighted += r.decisionScore * w;
                tempoWeighted += r.tempoScore * w;
                overallWeighted += r.totalScore * w;
            }

            if (weightSum <= 0.0001f) return default;

            return new RadarSummary
            {
                scenarioCount = results.Count,
                totalWeight = weightSum,
                scanScore = scanWeighted / weightSum,
                decisionScore = decisionWeighted / weightSum,
                tempoScore = tempoWeighted / weightSum,
                overallScore = overallWeighted / weightSum
            };
        }
    }
}
