using System.Collections.Generic;
using ITGI.Core;
using ITGI.Data;
using ITGI.Simulation;
using UnityEngine;

namespace ITGI.BuildSystem
{
    public struct SnapResult
    {
        public bool HasHit;
        public bool IsValidPlacement;
        public string StatusMessage;
        public Vector3 Position;
        public Quaternion Rotation;
        public Vector3 SurfaceNormal;
        public Vector3 HitPoint;
        public Collider HitCollider;
        public ContraptionPart TargetPart;
        public List<ContraptionPart> NearbyWeldCandidates;
    }

    /// <summary>
    /// Computes Hybrid Surface-Snap placement, free-angle / 15-degree stepped rotation around the hit surface normal,
    /// overlap penetration checks, and nearby weld candidate detection.
    /// </summary>
    public class SurfaceSnapper : MonoBehaviour
    {
        [Header("Raycast & Snap")]
        [SerializeField] private float maxBuildDistance = 12f;
        [SerializeField] private LayerMask snapSurfaceMask;
        [SerializeField] private LayerMask overlapCheckMask;
        [SerializeField] private LayerMask weldCandidateMask;

        [Header("Rotation")]
        [SerializeField] private bool snapAngleEnabled = true;
        [SerializeField] private float snapAngleStep = 15f;
        [SerializeField] private float fineRotateSpeed = 90f;

        [Header("Overlap & Welding")]
        [SerializeField] private float overlapShrinkTolerance = 0.04f;
        [SerializeField] private float nearbyWeldPadding = 0.08f;

        private readonly Collider[] overlapBuffer = new Collider[32];
        private readonly Collider[] weldBuffer = new Collider[32];

        public bool SnapAngleEnabled
        {
            get => snapAngleEnabled;
            set => snapAngleEnabled = value;
        }

        public float SnapAngleStep => snapAngleStep;
        public float FineRotateSpeed => fineRotateSpeed;
        public float CurrentRotationAngle { get; private set; }

        private void Awake()
        {
            EnsureDefaultLayerMasks();
        }

        public void EnsureDefaultLayerMasks()
        {
            if (snapSurfaceMask.value == 0)
            {
                snapSurfaceMask = (1 << 0)
                    | (1 << GameLayers.BuildPreview)
                    | (1 << GameLayers.WorkshopFloor);
            }

            if (overlapCheckMask.value == 0)
            {
                overlapCheckMask = (1 << GameLayers.BuildPreview)
                    | (1 << GameLayers.WorkshopFloor);
            }

            if (weldCandidateMask.value == 0)
            {
                weldCandidateMask = 1 << GameLayers.BuildPreview;
            }
        }

        public void RotateStep(int direction)
        {
            if (direction == 0)
            {
                return;
            }

            CurrentRotationAngle = NormalizeAngle(CurrentRotationAngle + Mathf.Sign(direction) * snapAngleStep);
            if (snapAngleEnabled)
            {
                CurrentRotationAngle = Mathf.Round(CurrentRotationAngle / snapAngleStep) * snapAngleStep;
                CurrentRotationAngle = NormalizeAngle(CurrentRotationAngle);
            }
        }

        public void RotateFine(float deltaDegrees)
        {
            CurrentRotationAngle = NormalizeAngle(CurrentRotationAngle + deltaDegrees);
        }

        public void ToggleSnapMode()
        {
            snapAngleEnabled = !snapAngleEnabled;
            if (snapAngleEnabled)
            {
                CurrentRotationAngle = NormalizeAngle(Mathf.Round(CurrentRotationAngle / snapAngleStep) * snapAngleStep);
            }
        }

        public void ResetRotation()
        {
            CurrentRotationAngle = 0f;
        }

        public static void ComputeAlignedPose(
            Vector3 hitPoint,
            Vector3 surfaceNormal,
            float rotationDegrees,
            Vector3 partSize,
            out Vector3 position,
            out Quaternion rotation)
        {
            Vector3 normal = surfaceNormal.sqrMagnitude > 0.0001f ? surfaceNormal.normalized : Vector3.up;
            Quaternion alignToNormal = Quaternion.FromToRotation(Vector3.up, normal);
            Quaternion spinAroundNormal = Quaternion.AngleAxis(rotationDegrees, normal);
            rotation = spinAroundNormal * alignToNormal;

            float halfHeight = Mathf.Max(0.025f, partSize.y * 0.5f);
            position = hitPoint + normal * halfHeight;
        }

        public bool TryComputeSnap(Ray ray, PartDataSO partData, out SnapResult result)
        {
            EnsureDefaultLayerMasks();
            result = new SnapResult
            {
                HasHit = false,
                IsValidPlacement = false,
                StatusMessage = "Aim at workshop floor or part",
                NearbyWeldCandidates = new List<ContraptionPart>()
            };

            if (partData == null)
            {
                result.StatusMessage = "No part selected";
                return false;
            }

            if (!Physics.Raycast(ray, out RaycastHit hit, maxBuildDistance, snapSurfaceMask, QueryTriggerInteraction.Ignore))
            {
                return false;
            }

            Vector3 partSize = partData.DefaultSize;
            ComputeAlignedPose(hit.point, hit.normal, CurrentRotationAngle, partSize, out Vector3 position, out Quaternion rotation);

            result.HasHit = true;
            result.HitPoint = hit.point;
            result.SurfaceNormal = hit.normal;
            result.HitCollider = hit.collider;
            result.Position = position;
            result.Rotation = rotation;
            result.TargetPart = hit.collider != null ? hit.collider.GetComponentInParent<ContraptionPart>() : null;

            bool hasOverlap = CheckOverlap(position, rotation, partSize);
            if (hasOverlap)
            {
                result.IsValidPlacement = false;
                result.StatusMessage = "Overlap detected - move or rotate part";
            }
            else
            {
                result.IsValidPlacement = true;
                result.StatusMessage = result.TargetPart != null
                    ? $"Weld to {result.TargetPart.PartData?.DisplayName ?? result.TargetPart.InstanceId}"
                    : "Place on Workshop Surface";
            }

            CollectNearbyWeldCandidates(position, rotation, partSize, result.TargetPart, result.NearbyWeldCandidates);
            return true;
        }

        public bool CheckOverlap(Vector3 center, Quaternion rotation, Vector3 partSize)
        {
            Vector3 halfExtents = new Vector3(
                Mathf.Max(0.01f, partSize.x * 0.5f - overlapShrinkTolerance),
                Mathf.Max(0.01f, partSize.y * 0.5f - overlapShrinkTolerance),
                Mathf.Max(0.01f, partSize.z * 0.5f - overlapShrinkTolerance));

            int count = Physics.OverlapBoxNonAlloc(
                center,
                halfExtents,
                overlapBuffer,
                rotation,
                overlapCheckMask,
                QueryTriggerInteraction.Ignore);

            for (int i = 0; i < count; i++)
            {
                Collider col = overlapBuffer[i];
                if (col != null && col.gameObject.layer != GameLayers.GhostPreview)
                {
                    return true;
                }
            }

            return false;
        }

        private void CollectNearbyWeldCandidates(
            Vector3 center,
            Quaternion rotation,
            Vector3 partSize,
            ContraptionPart primaryTarget,
            List<ContraptionPart> output)
        {
            output.Clear();
            if (primaryTarget != null && (primaryTarget.PartData == null || primaryTarget.PartData.CanBeWelded))
            {
                output.Add(primaryTarget);
            }

            Vector3 expandedHalfExtents = new Vector3(
                partSize.x * 0.5f + nearbyWeldPadding,
                partSize.y * 0.5f + nearbyWeldPadding,
                partSize.z * 0.5f + nearbyWeldPadding);

            int count = Physics.OverlapBoxNonAlloc(
                center,
                expandedHalfExtents,
                weldBuffer,
                rotation,
                weldCandidateMask,
                QueryTriggerInteraction.Ignore);

            for (int i = 0; i < count; i++)
            {
                Collider col = weldBuffer[i];
                if (col == null)
                {
                    continue;
                }

                ContraptionPart part = col.GetComponentInParent<ContraptionPart>();
                if (part != null &&
                    !output.Contains(part) &&
                    (part.PartData == null || part.PartData.CanBeWelded))
                {
                    output.Add(part);
                }
            }
        }

        private static float NormalizeAngle(float angle)
        {
            angle %= 360f;
            if (angle < 0f)
            {
                angle += 360f;
            }
            return angle;
        }
    }
}
