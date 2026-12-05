using System.Collections.Generic;
using UnityEngine;

namespace ITGI.Simulation
{
    /// <summary>
    /// Enforces PhysX stability settings: solver iterations (12/4), mass ratio clamping (<= 1:10),
    /// angular velocity caps, and combined center-of-mass calculation.
    /// </summary>
    public static class PhysicsStabilityHelper
    {
        public const int DefaultSolverIterations = 12;
        public const int DefaultSolverVelocityIterations = 4;
        public const float MaxMassRatio = 10f;
        public const float DefaultMaxAngularVelocity = 25f;
        public const float MinValidMass = 0.05f;
        public const float DefaultMaxDepenetrationVelocity = 2.0f;
        public const float DefaultCenterOfMassLowering = 0.12f;

        public static void ApplyGlobalSolverSettings(
            int solverIterations = DefaultSolverIterations,
            int solverVelocityIterations = DefaultSolverVelocityIterations)
        {
            Physics.defaultSolverIterations = Mathf.Max(1, solverIterations);
            Physics.defaultSolverVelocityIterations = Mathf.Max(1, solverVelocityIterations);
        }

        /// <summary>
        /// Computes Joint.massScale and Joint.connectedMassScale so the effective mass ratio seen by PhysX
        /// never exceeds maxRatio (default 10:1).
        /// In PhysX, massScale multiplies the inverse mass of bodyA (effectiveMassA = massA / massScale)
        /// and connectedMassScale multiplies the inverse mass of bodyB (effectiveMassB = massB / connectedMassScale).
        /// </summary>
        public static void CalculateClampedMassScales(
            float massA,
            float massB,
            float maxRatio,
            out float massScale,
            out float connectedMassScale)
        {
            float safeMassA = Mathf.Max(MinValidMass, massA);
            float safeMassB = Mathf.Max(MinValidMass, massB);
            float safeMaxRatio = Mathf.Max(1f, maxRatio);

            float ratioAOverB = safeMassA / safeMassB;
            if (ratioAOverB > safeMaxRatio)
            {
                float excess = ratioAOverB / safeMaxRatio;
                float factor = Mathf.Sqrt(excess);
                massScale = factor;
                connectedMassScale = 1f / factor;
                return;
            }

            float ratioBOverA = safeMassB / safeMassA;
            if (ratioBOverA > safeMaxRatio)
            {
                float excess = ratioBOverA / safeMaxRatio;
                float factor = Mathf.Sqrt(excess);
                connectedMassScale = factor;
                massScale = 1f / factor;
                return;
            }

            massScale = 1f;
            connectedMassScale = 1f;
        }

        public static float GetEffectiveMassRatio(
            float massA,
            float massB,
            float massScale,
            float connectedMassScale)
        {
            float effectiveA = Mathf.Max(MinValidMass, massA) / Mathf.Max(0.0001f, massScale);
            float effectiveB = Mathf.Max(MinValidMass, massB) / Mathf.Max(0.0001f, connectedMassScale);
            return Mathf.Max(effectiveA / effectiveB, effectiveB / effectiveA);
        }

        public static void ApplyMassRatioClamping(
            Joint joint,
            Rigidbody bodyA,
            Rigidbody bodyB,
            float maxRatio = MaxMassRatio)
        {
            if (joint == null || bodyA == null || bodyB == null)
            {
                return;
            }

            CalculateClampedMassScales(bodyA.mass, bodyB.mass, maxRatio, out float massScale, out float connectedMassScale);
            joint.massScale = massScale;
            joint.connectedMassScale = connectedMassScale;
        }

        public static void ConfigureRigidbodyStability(
            Rigidbody rb,
            float maxAngularVelocity = DefaultMaxAngularVelocity,
            int solverIterations = DefaultSolverIterations,
            int solverVelocityIterations = DefaultSolverVelocityIterations,
            float maxDepenetrationVelocity = DefaultMaxDepenetrationVelocity)
        {
            if (rb == null)
            {
                return;
            }

            rb.maxAngularVelocity = Mathf.Max(1f, maxAngularVelocity);
            rb.solverIterations = Mathf.Max(1, solverIterations);
            rb.solverVelocityIterations = Mathf.Max(1, solverVelocityIterations);
            rb.interpolation = RigidbodyInterpolation.Interpolate;
            // Caps the violent pop PhysX applies when overlapping colliders separate (wheel slamming
            // into the ground / parts resting inside each other) -> removes the self-bouncing car.
            rb.maxDepenetrationVelocity = Mathf.Clamp(maxDepenetrationVelocity, 0.1f, 10f);
        }

        /// <summary>
        /// Drops every body's center of mass a little so the contraption resists tipping over and
        /// the wheels keep load on the ground instead of hopping.
        /// </summary>
        public static int LowerCentersOfMass(
            IReadOnlyList<Rigidbody> bodies,
            float lowerByMeters = DefaultCenterOfMassLowering)
        {
            if (bodies == null || bodies.Count == 0 || lowerByMeters <= 0f)
            {
                return 0;
            }

            int changed = 0;
            for (int i = 0; i < bodies.Count; i++)
            {
                Rigidbody rb = bodies[i];
                if (rb == null || rb.isKinematic)
                {
                    continue;
                }

                Vector3 loweredWorldPoint = rb.worldCenterOfMass - Vector3.up * lowerByMeters;
                rb.centerOfMass = rb.transform.InverseTransformPoint(loweredWorldPoint);
                changed++;
            }

            return changed;
        }

        /// <summary>
        /// Physics.IgnoreCollision between EVERY collider of EVERY part on the same contraption.
        /// FixedJoint.enableCollision = false only disables the directly-jointed pair, so neighbouring
        /// parts (rail vs wheel vs seat, both wheel pairs, etc.) still collided and made the car kick
        /// and flip on its own. WheelColliders are skipped (they must keep hitting the ground).
        /// </summary>
        public static int IgnoreContraptionSelfCollisions(
            IReadOnlyList<ContraptionPart> parts,
            List<Collider[]> ignoredPairs)
        {
            if (ignoredPairs == null)
            {
                return 0;
            }

            ignoredPairs.Clear();

            List<Collider> colliders = new List<Collider>();
            if (parts != null)
            {
                for (int i = 0; i < parts.Count; i++)
                {
                    ContraptionPart part = parts[i];
                    if (part == null) continue;

                    Collider[] partColliders = part.Colliders;
                    if (partColliders == null) continue;

                    for (int c = 0; c < partColliders.Length; c++)
                    {
                        Collider col = partColliders[c];
                        if (col == null || col is WheelCollider) continue;
                        if (!colliders.Contains(col)) colliders.Add(col);
                    }
                }
            }

            int pairs = 0;
            for (int a = 0; a < colliders.Count; a++)
            {
                for (int b = a + 1; b < colliders.Count; b++)
                {
                    Collider colA = colliders[a];
                    Collider colB = colliders[b];
                    if (colA == null || colB == null) continue;

                    Physics.IgnoreCollision(colA, colB, true);
                    ignoredPairs.Add(new[] { colA, colB });
                    pairs++;
                }
            }

            return pairs;
        }

        /// <summary>Restores the intra-contraption collisions that were disabled for Simulate mode.</summary>
        public static void RestoreCollisionPairs(List<Collider[]> pairs)
        {
            if (pairs == null) return;

            for (int i = 0; i < pairs.Count; i++)
            {
                Collider[] pair = pairs[i];
                if (pair == null || pair.Length < 2 || pair[0] == null || pair[1] == null)
                {
                    continue;
                }

                Physics.IgnoreCollision(pair[0], pair[1], false);
            }

            pairs.Clear();
        }

        public static void ResetBodyVelocities(Rigidbody rb)
        {
            if (rb == null || rb.isKinematic)
            {
                return;
            }

#if UNITY_6000_0_OR_NEWER
            rb.linearVelocity = Vector3.zero;
#else
            rb.velocity = Vector3.zero;
#endif
            rb.angularVelocity = Vector3.zero;
        }

        public static bool ComputeCombinedCenterOfMass(
            IReadOnlyList<Rigidbody> bodies,
            out Vector3 worldCenterOfMass,
            out float totalMass)
        {
            worldCenterOfMass = Vector3.zero;
            totalMass = 0f;

            if (bodies == null || bodies.Count == 0)
            {
                return false;
            }

            Vector3 weightedSum = Vector3.zero;
            for (int i = 0; i < bodies.Count; i++)
            {
                Rigidbody rb = bodies[i];
                if (rb == null)
                {
                    continue;
                }

                float mass = Mathf.Max(MinValidMass, rb.mass);
                weightedSum += rb.worldCenterOfMass * mass;
                totalMass += mass;
            }

            if (totalMass <= 0f)
            {
                return false;
            }

            worldCenterOfMass = weightedSum / totalMass;
            return true;
        }
    }
}
