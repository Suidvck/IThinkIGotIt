using System;
using System.Collections.Generic;
using ITGI.Core;
using ITGI.Data;
using UnityEngine;

namespace ITGI.Simulation
{
    [RequireComponent(typeof(Rigidbody))]
    public class ContraptionPart : MonoBehaviour
    {
        private struct JointRecord
        {
            public Joint Joint;
            public string ConnectionId;
            public string OtherPartId;
        }

        [SerializeField] private string instanceId;
        [SerializeField] private PartDataSO partData;
        [SerializeField] private string hiddenTraitId;
        [SerializeField] private bool isSpecHidden;
        [SerializeField] private float camouflageEffectiveness;
        [SerializeField] private string appliedStickerTag = string.Empty;

        private Rigidbody cachedRigidbody;
        private Collider[] cachedColliders;
        private readonly List<JointRecord> hostedJoints = new List<JointRecord>();
        private HiddenTraitSO resolvedTrait;

        public event Action<ContraptionPart, float> ImpactOccurred;

        public string InstanceId => instanceId;
        public PartDataSO PartData => partData;
        public string HiddenTraitId => hiddenTraitId;
        public bool HasRealSpecDefect => !string.IsNullOrEmpty(hiddenTraitId);
        public bool IsSpecHidden => isSpecHidden;
        public float CamouflageEffectiveness => camouflageEffectiveness;
        public string AppliedStickerTag => appliedStickerTag;
        public HiddenTraitSO ResolvedTrait => resolvedTrait;
        public Rigidbody Rigidbody => cachedRigidbody != null ? cachedRigidbody : (cachedRigidbody = GetComponent<Rigidbody>());
        public Collider[] Colliders => cachedColliders ?? (cachedColliders = GetComponentsInChildren<Collider>(true));
        public int ActiveJointCount => hostedJoints.Count;

        public void SetResolvedTrait(HiddenTraitSO trait)
        {
            resolvedTrait = trait;
        }

        /// <summary>
        /// Set by a fake spec sticker when it is slapped onto this part (and cleared when peeled).
        /// Customers then only see the fake grade plate instead of the real black market spec.
        /// </summary>
        public void SetSpecHidden(bool hidden, float effectiveness, string stickerTag)
        {
            isSpecHidden = hidden;
            camouflageEffectiveness = hidden ? Mathf.Clamp01(effectiveness) : 0f;
            appliedStickerTag = hidden ? (stickerTag ?? string.Empty) : string.Empty;
        }

        public void GetHostedJoints(List<Joint> output)
        {
            if (output == null)
            {
                return;
            }

            for (int i = 0; i < hostedJoints.Count; i++)
            {
                if (hostedJoints[i].Joint != null)
                {
                    output.Add(hostedJoints[i].Joint);
                }
            }
        }

        private void Awake()
        {
            cachedRigidbody = GetComponent<Rigidbody>();
            cachedColliders = GetComponentsInChildren<Collider>(true);
        }

        public void Initialize(string id, PartDataSO data, string traitId = null)
        {
            instanceId = id;
            partData = data;
            hiddenTraitId = traitId;

            Rigidbody rb = Rigidbody;
            if (rb != null && partData != null)
            {
                rb.mass = partData.BaseMass;
            }
        }

        public void SetBuildModeState()
        {
            ClearHostedJoints();

            Rigidbody rb = Rigidbody;
            if (rb != null)
            {
                PhysicsStabilityHelper.ResetBodyVelocities(rb);
                rb.useGravity = false;
                rb.isKinematic = true;
                rb.collisionDetectionMode = CollisionDetectionMode.Discrete;
                if (partData != null)
                {
                    rb.mass = partData.BaseMass;
                }
            }

            GameLayers.SetLayerRecursively(gameObject, GameLayers.BuildPreview);
        }

        public void PrepareForSimulate(float maxAngularVelocity = PhysicsStabilityHelper.DefaultMaxAngularVelocity)
        {
            ClearHostedJoints();

            Rigidbody rb = Rigidbody;
            if (rb != null)
            {
                if (partData != null)
                {
                    rb.mass = partData.BaseMass;
                }

                PhysicsStabilityHelper.ResetBodyVelocities(rb);
                rb.isKinematic = true;
                rb.useGravity = true;
                PhysicsStabilityHelper.ConfigureRigidbodyStability(rb, maxAngularVelocity);
            }

            GameLayers.SetLayerRecursively(gameObject, GameLayers.Contraption);
        }

        public void ActivatePhysics()
        {
            Rigidbody rb = Rigidbody;
            if (rb == null)
            {
                return;
            }

            rb.isKinematic = false;
            rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            PhysicsStabilityHelper.ResetBodyVelocities(rb);
            rb.WakeUp();
        }

        public void RegisterHostedJoint(Joint joint, string connectionId, string otherPartId)
        {
            if (joint == null)
            {
                return;
            }

            hostedJoints.Add(new JointRecord
            {
                Joint = joint,
                ConnectionId = connectionId,
                OtherPartId = otherPartId
            });
        }

        public void ClearHostedJoints()
        {
            for (int i = hostedJoints.Count - 1; i >= 0; i--)
            {
                Joint joint = hostedJoints[i].Joint;
                if (joint != null)
                {
                    if (Application.isPlaying)
                    {
                        Destroy(joint);
                    }
                    else
                    {
                        DestroyImmediate(joint);
                    }
                }
            }

            hostedJoints.Clear();
        }

        public BlueprintPartData ToBlueprintPartData()
        {
            BlueprintPartData data = new BlueprintPartData
            {
                instanceId = instanceId,
                partDataId = partData != null ? partData.PartId : string.Empty,
                hiddenTraitId = string.IsNullOrEmpty(hiddenTraitId) ? null : hiddenTraitId
            };
            data.SetPosition(transform.position);
            data.SetRotation(transform.rotation);
            return data;
        }

        private void OnCollisionEnter(Collision collision)
        {
            if (collision == null || ImpactOccurred == null)
            {
                return;
            }

            float impact = collision.impulse.magnitude;
            if (impact <= 0.001f)
            {
                impact = collision.relativeVelocity.magnitude * (Rigidbody != null ? Rigidbody.mass : 1f);
            }

            ImpactOccurred.Invoke(this, impact);
        }

        private void OnJointBreak(float breakForce)
        {
            bool publishedSpecific = false;
            for (int i = hostedJoints.Count - 1; i >= 0; i--)
            {
                JointRecord rec = hostedJoints[i];
                if (rec.Joint == null)
                {
                    hostedJoints.RemoveAt(i);
                    publishedSpecific = true;
                    EventBus.Publish(new JointBrokenEvent(rec.ConnectionId, instanceId, rec.OtherPartId, breakForce));
                }
            }

            if (!publishedSpecific)
            {
                EventBus.Publish(new JointBrokenEvent(string.Empty, instanceId, string.Empty, breakForce));
            }
        }
    }
}
