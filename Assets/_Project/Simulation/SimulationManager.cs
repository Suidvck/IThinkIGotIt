using System;
using System.Collections.Generic;
using ITGI.Core;
using ITGI.Core.Interfaces;
using ITGI.Simulation.Actuators;
using ITGI.Simulation.Defects;
using UnityEngine;

namespace ITGI.Simulation
{
    /// <summary>
    /// Orchestrates Build-to-Simulate and Simulate-to-Build physics transitions, caching the pre-simulation
    /// blueprint so returning to Build Mode restores the exact original state, and binding runtime wires
    /// from IControlSource (Driver Seat, Control Switch) to IActuator components.
    /// </summary>
    public class SimulationManager : MonoBehaviour
    {
        [Header("Physics Stability Settings")]
        [SerializeField] private int solverIterations = PhysicsStabilityHelper.DefaultSolverIterations;
        [SerializeField] private int solverVelocityIterations = PhysicsStabilityHelper.DefaultSolverVelocityIterations;
        [SerializeField] private float maxAngularVelocity = PhysicsStabilityHelper.DefaultMaxAngularVelocity;
        [SerializeField] private bool disableJointPreprocessing = true;

        [Header("Defect Simulation (M3)")]
        [SerializeField] private DefectMonitor defectMonitor;

        private readonly List<ContraptionPart> activeParts = new List<ContraptionPart>();
        private readonly List<Joint> activeJoints = new List<Joint>();
        private readonly List<Rigidbody> activeBodies = new List<Rigidbody>();
        private readonly List<ActuatorBase> activeActuators = new List<ActuatorBase>();
        private readonly List<SeatController> activeSeats = new List<SeatController>();
        private readonly List<ControlSwitchController> activeSwitches = new List<ControlSwitchController>();
        private readonly List<IControlSource> activeControlSources = new List<IControlSource>();
        private readonly List<Collider[]> ignoredSelfCollisionPairs = new List<Collider[]>();

        public WorkshopMode CurrentMode { get; private set; } = WorkshopMode.Build;
        public BlueprintData CachedBlueprint { get; private set; }
        public IReadOnlyList<ContraptionPart> ActiveParts => activeParts;
        public IReadOnlyList<Joint> ActiveJoints => activeJoints;
        public IReadOnlyList<ActuatorBase> ActiveActuators => activeActuators;
        public IReadOnlyList<SeatController> ActiveSeats => activeSeats;
        public IReadOnlyList<ControlSwitchController> ActiveSwitches => activeSwitches;
        public float TotalContraptionMass { get; private set; }
        public Vector3 CombinedCenterOfMass { get; private set; }
        public int ActiveWireCount { get; private set; }
        public DefectMonitor DefectMonitor => defectMonitor;
        public int IgnoredSelfCollisionPairCount => ignoredSelfCollisionPairs.Count;

        private void Awake()
        {
            PhysicsStabilityHelper.ApplyGlobalSolverSettings(solverIterations, solverVelocityIterations);
            if (defectMonitor == null)
            {
                defectMonitor = GetComponent<DefectMonitor>();
            }
        }

        public void ConfigureDefectMonitor(DefectMonitor monitor)
        {
            defectMonitor = monitor;
        }

        public bool EnterSimulateMode(
            BlueprintData currentBlueprint,
            IReadOnlyDictionary<string, ContraptionPart> spawnedParts)
        {
            if (CurrentMode == WorkshopMode.Simulate)
            {
                return false;
            }

            PhysicsStabilityHelper.ApplyGlobalSolverSettings(solverIterations, solverVelocityIterations);

            // 1. Cache blueprint before physics starts so ExitSimulateMode restores 100% original layout.
            CachedBlueprint = currentBlueprint != null ? currentBlueprint.Clone() : new BlueprintData();

            activeParts.Clear();
            activeJoints.Clear();
            activeBodies.Clear();
            activeActuators.Clear();
            activeSeats.Clear();
            activeSwitches.Clear();
            activeControlSources.Clear();
            ActiveWireCount = 0;

            if (spawnedParts != null)
            {
                // 2. Switch every part to Contraption layer and reset velocities while still kinematic.
                foreach (KeyValuePair<string, ContraptionPart> kvp in spawnedParts)
                {
                    ContraptionPart part = kvp.Value;
                    if (part == null)
                    {
                        continue;
                    }

                    part.PrepareForSimulate(maxAngularVelocity);
                    activeParts.Add(part);
                    if (part.Rigidbody != null)
                    {
                        activeBodies.Add(part.Rigidbody);
                    }

                    ActuatorBase actuator = part.GetComponent<ActuatorBase>();
                    if (actuator != null)
                    {
                        activeActuators.Add(actuator);
                    }

                    SeatController seat = part.GetComponent<SeatController>();
                    if (seat != null)
                    {
                        activeSeats.Add(seat);
                    }

                    ControlSwitchController sw = part.GetComponent<ControlSwitchController>();
                    if (sw != null)
                    {
                        activeSwitches.Add(sw);
                    }

                    IControlSource controlSource = part.GetComponent<IControlSource>();
                    if (controlSource != null)
                    {
                        controlSource.ClearWires();
                        activeControlSources.Add(controlSource);
                    }
                }

                // 2.5. Resolve HiddenTraitSO before JointFactory creates joints (so Brittle/OverSpec breakForce applies).
                if (defectMonitor != null)
                {
                    defectMonitor.ResolveTraitsForParts(activeParts);
                }

                // 3. Create all joints while bodies are still aligned and kinematic.
                if (CachedBlueprint.connections != null)
                {
                    HashSet<string> createdConnectionIds = new HashSet<string>();
                    for (int i = 0; i < CachedBlueprint.connections.Count; i++)
                    {
                        BlueprintConnectionData conn = CachedBlueprint.connections[i];
                        if (conn == null || string.IsNullOrEmpty(conn.partAId) || string.IsNullOrEmpty(conn.partBId))
                        {
                            continue;
                        }

                        if (!string.IsNullOrEmpty(conn.connectionId) && !createdConnectionIds.Add(conn.connectionId))
                        {
                            continue;
                        }

                        if (spawnedParts.TryGetValue(conn.partAId, out ContraptionPart partA) &&
                            spawnedParts.TryGetValue(conn.partBId, out ContraptionPart partB))
                        {
                            Joint created = JointFactory.CreateJoint(partA, partB, conn, disableJointPreprocessing);
                            if (created != null)
                            {
                                activeJoints.Add(created);
                            }
                        }
                    }
                }

                // 4. Bind runtime wires from BlueprintData.wires[] to live IControlSource -> IActuator instances.
                if (CachedBlueprint.wires != null)
                {
                    for (int i = 0; i < CachedBlueprint.wires.Count; i++)
                    {
                        BlueprintWireData wire = CachedBlueprint.wires[i];
                        if (wire == null || string.IsNullOrEmpty(wire.sourcePartId) || string.IsNullOrEmpty(wire.targetPartId))
                        {
                            continue;
                        }

                        if (spawnedParts.TryGetValue(wire.sourcePartId, out ContraptionPart sourcePart) &&
                            spawnedParts.TryGetValue(wire.targetPartId, out ContraptionPart targetPart))
                        {
                            IControlSource source = sourcePart.GetComponent<IControlSource>();
                            IActuator target = targetPart.GetComponent<IActuator>();
                            if (source != null && target != null)
                            {
                                source.AddWire(target, wire.bindingName);
                                ActiveWireCount++;
                            }
                        }
                    }
                }

                // 5. Unlock all rigidbodies simultaneously so gravity/constraints engage in sync.
                for (int i = 0; i < activeParts.Count; i++)
                {
                    activeParts[i].ActivatePhysics();
                }

                // 5b. Kill ALL intra-contraption self-collision (adjacent parts that are not a directly
                // jointed pair used to smash into each other and kick/flip the car while driving).
                PhysicsStabilityHelper.IgnoreContraptionSelfCollisions(activeParts, ignoredSelfCollisionPairs);

                // 5c. Cap depenetration pops and re-apply solver settings on every body.
                for (int i = 0; i < activeBodies.Count; i++)
                {
                    PhysicsStabilityHelper.ConfigureRigidbodyStability(
                        activeBodies[i], maxAngularVelocity, solverIterations, solverVelocityIterations);
                }
            }

            PhysicsStabilityHelper.ComputeCombinedCenterOfMass(
                activeBodies,
                out Vector3 com,
                out float totalMass);

            CombinedCenterOfMass = com;
            TotalContraptionMass = totalMass;

            // Lower the center of mass so the buggy resists tipping over on its own.
            PhysicsStabilityHelper.LowerCentersOfMass(activeBodies, PhysicsStabilityHelper.DefaultCenterOfMassLowering);

            // 6. Start actuators after mass is computed (allows WheelCollider mass-adaptive suspension).
            for (int i = 0; i < activeActuators.Count; i++)
            {
                activeActuators[i].OnSimulationStart(TotalContraptionMass);
            }

            // 7. Start DefectMonitor for all traited parts in the contraption.
            if (defectMonitor != null)
            {
                defectMonitor.BeginMonitoring(activeParts, activeJoints);
            }

            WorkshopMode prev = CurrentMode;
            CurrentMode = WorkshopMode.Simulate;
            EventBus.Publish(new ModeChangedEvent(prev, CurrentMode));
            return true;
        }

        public bool ExitSimulateMode(Action<BlueprintData> restoreBuildCallback)
        {
            if (CurrentMode == WorkshopMode.Build)
            {
                return false;
            }

            if (defectMonitor != null)
            {
                defectMonitor.StopMonitoring();
            }

            for (int i = 0; i < activeSeats.Count; i++)
            {
                if (activeSeats[i] != null && activeSeats[i].IsOccupied)
                {
                    activeSeats[i].ExitSeat();
                }
            }

            for (int i = 0; i < activeActuators.Count; i++)
            {
                if (activeActuators[i] != null)
                {
                    activeActuators[i].OnSimulationStop();
                }
            }

            for (int i = 0; i < activeControlSources.Count; i++)
            {
                activeControlSources[i]?.ClearWires();
            }

            // Restore the intra-contraption collisions disabled for Simulate mode.
            PhysicsStabilityHelper.RestoreCollisionPairs(ignoredSelfCollisionPairs);

            for (int i = 0; i < activeParts.Count; i++)
            {
                if (activeParts[i] != null)
                {
                    activeParts[i].SetBuildModeState();
                }
            }

            activeParts.Clear();
            activeJoints.Clear();
            activeBodies.Clear();
            activeActuators.Clear();
            activeSeats.Clear();
            activeSwitches.Clear();
            activeControlSources.Clear();
            ActiveWireCount = 0;
            TotalContraptionMass = 0f;
            CombinedCenterOfMass = Vector3.zero;

            WorkshopMode prev = CurrentMode;
            CurrentMode = WorkshopMode.Build;

            BlueprintData restoreCopy = CachedBlueprint != null ? CachedBlueprint.Clone() : new BlueprintData();
            restoreBuildCallback?.Invoke(restoreCopy);

            EventBus.Publish(new ModeChangedEvent(prev, CurrentMode));
            return true;
        }

        public SeatController FindNearestSeat(Vector3 worldPosition, float maxDistance = float.PositiveInfinity)
        {
            SeatController best = null;
            float bestSqr = maxDistance * maxDistance;

            for (int i = 0; i < activeSeats.Count; i++)
            {
                SeatController seat = activeSeats[i];
                if (seat == null)
                {
                    continue;
                }

                float sqr = (seat.transform.position - worldPosition).sqrMagnitude;
                if (sqr <= bestSqr)
                {
                    bestSqr = sqr;
                    best = seat;
                }
            }

            return best;
        }

        public SeatController GetOccupiedSeat()
        {
            for (int i = 0; i < activeSeats.Count; i++)
            {
                if (activeSeats[i] != null && activeSeats[i].IsOccupied)
                {
                    return activeSeats[i];
                }
            }
            return null;
        }
    }
}
