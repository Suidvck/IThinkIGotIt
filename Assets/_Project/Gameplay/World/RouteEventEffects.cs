using System.Collections.Generic;
using ITGI.Core;
using ITGI.Gameplay.Cat;
using ITGI.Gameplay.Economy;
using ITGI.Simulation;
using UnityEngine;

namespace ITGI.Gameplay.World
{
    /// <summary>
    /// Applies the physical / adhesion / joint consequences of the 12 route events
    /// (Cat_Care_Route_Events_And_CoverUp_v1 §B). It only ever uses the existing systems: forces on the
    /// contraption rigidbodies, <see cref="ITGI.Gameplay.FakeSpecSticker"/> adhesion and joint break forces.
    /// </summary>
    public class RouteEventEffects : MonoBehaviour
    {
        private const float CrosswindForceNewtons = 1800f;
        private const float StickerWheelWobbleLoss = 15f;
        private const float StickerRainLoss = 10f;
        private const float StickerRumorLoss = 20f;
        private const float StickerGangChaseLoss = 20f;

        private sealed class ActiveEffect
        {
            public RouteEventType Type;
            public float Remaining;
            public float NextTick;
            public float Phase;
        }

        [Header("Wiring")]
        [SerializeField] private SimulationManager simulationManager;
        [SerializeField] private CatCareManager catCareManager;
        [SerializeField] private EconomyManager economyManager;
        [SerializeField] private HeatManager heatManager;
        [SerializeField] private Material baleMaterial;

        private readonly List<ActiveEffect> activeEffects = new List<ActiveEffect>();
        private readonly List<GameObject> spawnedProps = new List<GameObject>();

        public void ConfigureReferences(
            SimulationManager simulation,
            CatCareManager cat,
            EconomyManager economy,
            HeatManager heat,
            Material hayMaterial)
        {
            simulationManager = simulation;
            catCareManager = cat;
            economyManager = economy;
            heatManager = heat;
            baleMaterial = hayMaterial;
        }

        public int ActiveEffectCount => activeEffects.Count;

        // ------------------------------------------------------------------ lifecycle

        public void ClearAll()
        {
            activeEffects.Clear();
            for (int i = spawnedProps.Count - 1; i >= 0; i--)
            {
                if (spawnedProps[i] != null) Destroy(spawnedProps[i]);
            }
            spawnedProps.Clear();
        }

        /// <summary>Starts a timed effect. Instant effects are handled by the dedicated Apply* helpers.</summary>
        public void BeginEffect(RouteEventType type)
        {
            float duration = RouteEventCatalog.GetDuration(type);
            if (duration <= 0f)
            {
                return;
            }

            activeEffects.Add(new ActiveEffect
            {
                Type = type,
                Remaining = duration,
                NextTick = type == RouteEventType.SuddenRain ? 10f : 0f,
                Phase = 0f
            });
        }

        private void FixedUpdate()
        {
            if (activeEffects.Count == 0)
            {
                return;
            }

            float dt = Time.fixedDeltaTime;
            Rigidbody body = ResolveContraptionBody();

            for (int i = activeEffects.Count - 1; i >= 0; i--)
            {
                ActiveEffect effect = activeEffects[i];
                effect.Remaining -= dt;
                effect.Phase += dt;

                if (body != null)
                {
                    ApplyForce(effect, body, dt);
                }

                if (effect.Type == RouteEventType.SuddenRain)
                {
                    effect.NextTick -= dt;
                    if (effect.NextTick <= 0f)
                    {
                        effect.NextTick = 10f;
                        ApplyStickerLossToAll(StickerRainLoss);
                    }
                }

                if (effect.Remaining <= 0f)
                {
                    activeEffects.RemoveAt(i);
                }
            }
        }

        private void ApplyForce(ActiveEffect effect, Rigidbody body, float dt)
        {
            float mass = Mathf.Max(1f, body.mass);

            switch (effect.Type)
            {
                case RouteEventType.OilSlick:
                {
                    // Slippery road: poor grip kills acceleration and adds a little sideways wander.
                    Vector3 velocity = body.linearVelocity;
                    if (velocity.sqrMagnitude > 0.25f)
                    {
                        body.AddForce(-velocity.normalized * mass * 4.5f, ForceMode.Force);
                    }
                    body.AddForce(Vector3.right * (Mathf.Sin(effect.Phase * 5f) * mass * 1.2f), ForceMode.Force);
                    break;
                }

                case RouteEventType.CrosswindGust:
                {
                    float sign = Mathf.Sin(effect.Phase * 2.1f) >= 0f ? 1f : -1f;
                    body.AddForce(Vector3.right * (sign * CrosswindForceNewtons), ForceMode.Force);
                    break;
                }

                case RouteEventType.PotholePatch:
                {
                    if (effect.Phase >= 0.35f)
                    {
                        effect.Phase = 0f;
                        body.AddForce(Vector3.up * (mass * 2.6f), ForceMode.Impulse);
                        body.AddTorque(new Vector3(0f, 0f, Random.Range(-1f, 1f) * mass * 0.35f), ForceMode.Impulse);
                    }
                    break;
                }

                case RouteEventType.CatOnLap:
                {
                    body.AddForce(Vector3.right * (Mathf.Sin(effect.Phase * 11f) * mass * 2.2f), ForceMode.Force);
                    break;
                }

                case RouteEventType.SuddenRain:
                {
                    Vector3 velocity = body.linearVelocity;
                    if (velocity.sqrMagnitude > 0.25f)
                    {
                        body.AddForce(-velocity.normalized * mass * 2.2f, ForceMode.Force);
                    }
                    break;
                }
            }
        }

        // ------------------------------------------------------------------ instant effects

        /// <summary>WheelWobble: every applied sticker loses 15 adhesion.</summary>
        public int ApplyWheelWobble() => ApplyStickerLossToAll(StickerWheelWobbleLoss);

        /// <summary>RumorMonger: one random fake sticker loses 20 adhesion.</summary>
        public bool ApplyRumorMonger(float? forcedRoll = null)
        {
            List<ITGI.Gameplay.FakeSpecSticker> stickers = CollectAppliedStickers();
            if (stickers.Count == 0)
            {
                return false;
            }

            int index = forcedRoll.HasValue
                ? Mathf.Clamp(Mathf.FloorToInt(forcedRoll.Value * stickers.Count), 0, stickers.Count - 1)
                : Random.Range(0, stickers.Count);
            stickers[index].ApplyAdhesionLoss(StickerRumorLoss);
            return true;
        }

        /// <summary>Loses adhesion on all applied stickers. Returns how many sheets were touched.</summary>
        public int ApplyStickerLossToAll(float amount)
        {
            List<ITGI.Gameplay.FakeSpecSticker> stickers = CollectAppliedStickers();
            int touched = 0;
            for (int i = 0; i < stickers.Count; i++)
            {
                stickers[i].ApplyAdhesionLoss(amount);
                touched++;
            }
            return touched;
        }

        /// <summary>§B2 FallenBales: three hay bales roll onto the road 25 m ahead.</summary>
        public int SpawnBalesOnRoad(float z)
        {
            int spawned = 0;
            for (int i = 0; i < 3; i++)
            {
                GameObject bale = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                bale.name = $"RouteEvent_FallenBale_{i + 1}";
                bale.transform.SetParent(transform, false);
                bale.transform.position = new Vector3(-2.4f + i * 2.4f, 0.7f, z);
                bale.transform.rotation = Quaternion.Euler(0f, 90f, 0f);
                bale.transform.localScale = new Vector3(1.15f, 0.65f, 1.15f);

                if (baleMaterial != null)
                {
                    MeshRenderer renderer = bale.GetComponent<MeshRenderer>();
                    if (renderer != null) renderer.sharedMaterial = baleMaterial;
                }

                Rigidbody body = bale.AddComponent<Rigidbody>();
                body.mass = 28f;
                body.linearDamping = 0.6f;
                body.angularDamping = 0.8f;

                spawnedProps.Add(bale);
                spawned++;
            }

            return spawned;
        }

        /// <summary>§B2 FarmerBlockade "ชน": 35% chance a joint gives way (break force set to 0 = breaks now).</summary>
        public bool TryBreakRandomJoint(float chance, float? forcedRoll = null)
        {
            float roll = forcedRoll ?? Random.value;
            if (roll >= chance || simulationManager == null)
            {
                return false;
            }

            IReadOnlyList<Joint> joints = simulationManager.ActiveJoints;
            if (joints == null || joints.Count == 0)
            {
                return false;
            }

            int index = Random.Range(0, joints.Count);
            Joint joint = joints[index];
            if (joint == null)
            {
                return false;
            }

            joint.breakForce = 0f;
            joint.breakTorque = 0f;
            EventBus.Publish(new WorkshopNotificationEvent("รถชนรถไถ — ข้อต่อฉีกขาด!", isWarning: true));
            return true;
        }

        /// <summary>GangToll "ไม่จ่าย": a 30 s chase that can shake one sheet loose.</summary>
        public bool ApplyGangChaseHit(float chance, float? forcedRoll = null)
        {
            float roll = forcedRoll ?? Random.value;
            if (roll >= chance)
            {
                return false;
            }

            return ApplyRumorMonger();
        }

        public void ApplyCatStatDelta(int health, int fatness, int mood)
        {
            catCareManager?.ApplyStatDelta(health, fatness, mood);
        }

        // ------------------------------------------------------------------ helpers

        private Rigidbody ResolveContraptionBody()
        {
            if (simulationManager == null)
            {
                return null;
            }

            IReadOnlyList<ContraptionPart> parts = simulationManager.ActiveParts;
            if (parts == null)
            {
                return null;
            }

            Rigidbody heaviest = null;
            float bestMass = 0f;
            for (int i = 0; i < parts.Count; i++)
            {
                ContraptionPart part = parts[i];
                if (part == null) continue;
                Rigidbody body = part.Rigidbody;
                if (body == null || body.isKinematic) continue;
                if (body.mass > bestMass)
                {
                    bestMass = body.mass;
                    heaviest = body;
                }
            }

            return heaviest;
        }

        private List<ITGI.Gameplay.FakeSpecSticker> CollectAppliedStickers()
        {
            List<ITGI.Gameplay.FakeSpecSticker> result = new List<ITGI.Gameplay.FakeSpecSticker>();
            ITGI.Gameplay.FakeSpecSticker[] stickers =
                FindObjectsByType<ITGI.Gameplay.FakeSpecSticker>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            for (int i = 0; i < stickers.Length; i++)
            {
                if (stickers[i] != null && stickers[i].IsApplied)
                {
                    result.Add(stickers[i]);
                }
            }
            return result;
        }
    }
}
