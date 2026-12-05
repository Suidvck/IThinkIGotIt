using System.Collections.Generic;
using ITGI.Data;
using UnityEngine;

namespace ITGI.Gameplay.Contracts
{
    /// <summary>
    /// Live run telemetry sampled during Simulate Mode for modular contract evaluation
    /// (zone arrival, speed, mass, category counts, lift height, peak G-force, and stability dwell time).
    /// </summary>
    public class ContractTelemetry
    {
        public readonly HashSet<string> ReachedZoneIds = new HashSet<string>();
        public readonly Dictionary<PartCategory, int> PartCountsByCategory = new Dictionary<PartCategory, int>();

        public string CurrentZoneId { get; set; } = string.Empty;
        public float TotalMass { get; set; }
        public float PeakSpeedMps { get; set; }
        public float CurrentSpeedMps { get; set; }
        public float PeakGForce { get; set; }
        public float CurrentGForce { get; set; }
        public float PeakLiftHeight { get; set; }
        public float CurrentLiftHeight { get; set; }
        public float StableHoldSeconds { get; set; }
        public int BrokenJointCount { get; set; }

        public void Reset()
        {
            ReachedZoneIds.Clear();
            PartCountsByCategory.Clear();
            CurrentZoneId = string.Empty;
            TotalMass = 0f;
            PeakSpeedMps = 0f;
            CurrentSpeedMps = 0f;
            PeakGForce = 0f;
            CurrentGForce = 0f;
            PeakLiftHeight = 0f;
            CurrentLiftHeight = 0f;
            StableHoldSeconds = 0f;
            BrokenJointCount = 0;
        }

        public int GetPartCount(PartCategory category)
        {
            return PartCountsByCategory.TryGetValue(category, out int count) ? count : 0;
        }

        public void SetPartCount(PartCategory category, int count)
        {
            PartCountsByCategory[category] = Mathf.Max(0, count);
        }

        public void RecordZonePresence(string zoneId, float heightAboveZoneFloor, float deltaTime, bool isStable)
        {
            if (string.IsNullOrWhiteSpace(zoneId))
            {
                return;
            }

            CurrentZoneId = zoneId;
            ReachedZoneIds.Add(zoneId);

            CurrentLiftHeight = Mathf.Max(0f, heightAboveZoneFloor);
            if (CurrentLiftHeight > PeakLiftHeight)
            {
                PeakLiftHeight = CurrentLiftHeight;
            }

            if (isStable && deltaTime > 0f)
            {
                StableHoldSeconds += deltaTime;
            }
            else if (!isStable)
            {
                StableHoldSeconds = Mathf.Max(0f, StableHoldSeconds - deltaTime * 0.5f);
            }
        }

        public void RecordKinematics(float speedMps, float gForce)
        {
            CurrentSpeedMps = Mathf.Max(0f, speedMps);
            if (CurrentSpeedMps > PeakSpeedMps)
            {
                PeakSpeedMps = CurrentSpeedMps;
            }

            CurrentGForce = Mathf.Max(0f, gForce);
            if (CurrentGForce > PeakGForce)
            {
                PeakGForce = CurrentGForce;
            }
        }
    }
}
