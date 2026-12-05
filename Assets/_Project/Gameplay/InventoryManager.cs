using System.Collections.Generic;
using ITGI.Core;
using ITGI.Core.Interfaces;
using ITGI.Data;
using UnityEngine;

namespace ITGI.Gameplay
{
    /// <summary>
    /// Manages owned PartInstances (clean Hardware Store parts and Black Market traited parts),
    /// synchronizes placement/removal with BuildManager via IPartInventoryProvider, and records
    /// discovered hidden traits when DefectMonitor observes them in Simulate Mode.
    /// </summary>
    public class InventoryManager : MonoBehaviour, IPartInventoryProvider
    {
        [Header("Catalogs")]
        [SerializeField] private PartCatalogSO partCatalog;
        [SerializeField] private TraitCatalogSO traitCatalog;

        [Header("Behavior")]
        [SerializeField] private bool useInventoryEnforcement = true;
        [SerializeField] private bool seedStarterKitOnAwake = true;

        private readonly List<PartInstance> ownedParts = new List<PartInstance>();
        private readonly Dictionary<string, PartInstance> instanceLookup = new Dictionary<string, PartInstance>();
        private int nextInstanceCounter = 1;
        private string selectedInstanceId;
        private bool hasSeeded;

        public PartCatalogSO PartCatalog => partCatalog;
        public TraitCatalogSO TraitCatalog => traitCatalog;
        public IReadOnlyList<PartInstance> OwnedParts => ownedParts;
        public int TotalOwnedCount => ownedParts.Count;
        public string SelectedInstanceId => selectedInstanceId;

        public bool UseInventoryEnforcement
        {
            get => useInventoryEnforcement;
            set => useInventoryEnforcement = value;
        }

        private void Awake()
        {
            if (seedStarterKitOnAwake && !hasSeeded && partCatalog != null && ownedParts.Count == 0)
            {
                SeedStarterWorkshopKit();
            }
        }

        private void OnEnable()
        {
            EventBus.Subscribe<DefectCueTriggeredEvent>(OnDefectCueTriggered);
        }

        private void OnDisable()
        {
            EventBus.Unsubscribe<DefectCueTriggeredEvent>(OnDefectCueTriggered);
        }

        public void ConfigureReferences(
            PartCatalogSO parts,
            TraitCatalogSO traits,
            bool enforceInventory = true,
            bool seedStarter = true)
        {
            partCatalog = parts;
            traitCatalog = traits;
            useInventoryEnforcement = enforceInventory;
            seedStarterKitOnAwake = seedStarter;
        }

        public void SeedStarterWorkshopKit()
        {
            if (partCatalog == null)
            {
                return;
            }

            hasSeeded = true;
            GrantCleanParts("steel_beam", 8);
            GrantCleanParts("wood_plank", 6);
            GrantCleanParts("metal_plate", 4);
            GrantCleanParts("weight_block", 2);
            GrantCleanParts("rubber_bumper", 4);
            GrantCleanParts("small_wheel", 4);
            GrantCleanParts("large_wheel", 2);
            GrantCleanParts("electric_motor", 2);
            GrantCleanParts("gas_engine", 1);
            GrantCleanParts("hinge", 2);
            GrantCleanParts("bearing", 2);
            GrantCleanParts("spring", 2);
            GrantCleanParts("piston", 2);
            GrantCleanParts("rope_cable", 2);
            GrantCleanParts("winch_hook", 1);
            GrantCleanParts("driver_seat", 1);
            GrantCleanParts("control_switch", 2);
            GrantCleanParts("headlight_horn", 2);
            // Non-vehicle contraption & furniture parts (4th shelf rack)
            GrantCleanParts("fan_blade", 2);
            GrantCleanParts("saw_blade", 2);
            GrantCleanParts("rocket_thruster", 2);
            GrantCleanParts("cargo_crate", 3);
            GrantCleanParts("table_frame", 2);
            GrantCleanParts("lamp_bulb", 2);
            PublishInventoryChanged();
        }

        public void GrantCleanParts(string partDataId, int count)
        {
            if (partCatalog == null || count <= 0)
            {
                return;
            }

            PartDataSO data = partCatalog.GetById(partDataId);
            if (data == null)
            {
                return;
            }

            for (int i = 0; i < count; i++)
            {
                AddPartInstance(new PartInstance(GenerateInstanceId(), data, null, fromBlackMarket: false, pricePaid: data.BasePrice), publishEvent: false);
            }
        }

        public PartInstance CreateAndAddPart(
            PartDataSO partData,
            HiddenTraitSO hiddenTrait = null,
            bool fromBlackMarket = false,
            int pricePaid = 0)
        {
            if (partData == null)
            {
                return null;
            }

            PartInstance instance = new PartInstance(GenerateInstanceId(), partData, hiddenTrait, fromBlackMarket, pricePaid);
            AddPartInstance(instance, publishEvent: true);
            return instance;
        }

        public void AddPartInstance(PartInstance instance, bool publishEvent = true)
        {
            if (instance == null || string.IsNullOrWhiteSpace(instance.InstanceId))
            {
                return;
            }

            if (instanceLookup.ContainsKey(instance.InstanceId))
            {
                return;
            }

            ownedParts.Add(instance);
            instanceLookup[instance.InstanceId] = instance;

            if (publishEvent)
            {
                PublishInventoryChanged();
            }
        }

        public bool RemovePartInstance(string instanceId)
        {
            if (string.IsNullOrWhiteSpace(instanceId) || !instanceLookup.TryGetValue(instanceId, out PartInstance inst))
            {
                return false;
            }

            instanceLookup.Remove(instanceId);
            ownedParts.Remove(inst);
            if (selectedInstanceId == instanceId)
            {
                selectedInstanceId = null;
            }

            PublishInventoryChanged();
            return true;
        }

        public void ClearInventory()
        {
            ownedParts.Clear();
            instanceLookup.Clear();
            selectedInstanceId = null;
            hasSeeded = false;
            PublishInventoryChanged();
        }

        public PartInstance GetInstance(string instanceId)
        {
            if (string.IsNullOrWhiteSpace(instanceId))
            {
                return null;
            }

            return instanceLookup.TryGetValue(instanceId, out PartInstance inst) ? inst : null;
        }

        public bool SelectSpecificInstance(string instanceId)
        {
            if (string.IsNullOrWhiteSpace(instanceId))
            {
                selectedInstanceId = null;
                EventBus.Publish(new SelectedInventoryInstanceChangedEvent(string.Empty, string.Empty));
                return true;
            }

            PartInstance inst = GetInstance(instanceId);
            if (inst == null || inst.IsPlacedInWorkshop)
            {
                return false;
            }

            selectedInstanceId = inst.InstanceId;
            EventBus.Publish(new SelectedInventoryInstanceChangedEvent(inst.InstanceId, inst.PartDataId));
            return true;
        }

        public int GetTotalCount(string partDataId = null)
        {
            if (string.IsNullOrWhiteSpace(partDataId))
            {
                return ownedParts.Count;
            }

            int count = 0;
            for (int i = 0; i < ownedParts.Count; i++)
            {
                if (ownedParts[i].PartDataId == partDataId)
                {
                    count++;
                }
            }
            return count;
        }

        public int GetAvailableCount(string partDataId = null)
        {
            int count = 0;
            for (int i = 0; i < ownedParts.Count; i++)
            {
                PartInstance inst = ownedParts[i];
                if (!inst.IsPlacedInWorkshop &&
                    (string.IsNullOrWhiteSpace(partDataId) || inst.PartDataId == partDataId))
                {
                    count++;
                }
            }
            return count;
        }

        public bool HasAvailablePart(string partDataId)
        {
            return GetAvailableCount(partDataId) > 0;
        }

        public List<PartInstance> GetAvailableInstances(string partDataId = null)
        {
            List<PartInstance> result = new List<PartInstance>();
            for (int i = 0; i < ownedParts.Count; i++)
            {
                PartInstance inst = ownedParts[i];
                if (!inst.IsPlacedInWorkshop &&
                    (string.IsNullOrWhiteSpace(partDataId) || inst.PartDataId == partDataId))
                {
                    result.Add(inst);
                }
            }
            return result;
        }

        public bool TryReserveForPlacement(string partDataId, out string reservedInstanceId, out string hiddenTraitId)
        {
            reservedInstanceId = null;
            hiddenTraitId = null;

            if (string.IsNullOrWhiteSpace(partDataId))
            {
                return false;
            }

            // Prefer the specifically chosen instance from InventoryUI if it matches and is still available.
            if (!string.IsNullOrWhiteSpace(selectedInstanceId) &&
                instanceLookup.TryGetValue(selectedInstanceId, out PartInstance preferred) &&
                !preferred.IsPlacedInWorkshop &&
                preferred.PartDataId == partDataId)
            {
                preferred.IsPlacedInWorkshop = true;
                reservedInstanceId = preferred.InstanceId;
                hiddenTraitId = preferred.HiddenTraitId;
                selectedInstanceId = null;
                PublishInventoryChanged();
                return true;
            }

            // Otherwise reserve the first available unplaced instance of this part type.
            for (int i = 0; i < ownedParts.Count; i++)
            {
                PartInstance inst = ownedParts[i];
                if (!inst.IsPlacedInWorkshop && inst.PartDataId == partDataId)
                {
                    inst.IsPlacedInWorkshop = true;
                    reservedInstanceId = inst.InstanceId;
                    hiddenTraitId = inst.HiddenTraitId;
                    PublishInventoryChanged();
                    return true;
                }
            }

            return false;
        }

        public void MarkInstancePlaced(string instanceId, string partDataId, string hiddenTraitId)
        {
            if (string.IsNullOrWhiteSpace(instanceId))
            {
                return;
            }

            if (instanceLookup.TryGetValue(instanceId, out PartInstance existing))
            {
                existing.IsPlacedInWorkshop = true;
                if (selectedInstanceId == instanceId)
                {
                    selectedInstanceId = null;
                }
                PublishInventoryChanged();
                return;
            }

            // If a Blueprint loaded an instance not currently in inventory, register it as placed.
            if (partCatalog != null)
            {
                PartDataSO data = partCatalog.GetById(partDataId);
                if (data != null)
                {
                    HiddenTraitSO trait = traitCatalog != null ? traitCatalog.GetById(hiddenTraitId) : null;
                    PartInstance imported = new PartInstance(instanceId, data, trait, fromBlackMarket: trait != null, pricePaid: 0)
                    {
                        IsPlacedInWorkshop = true
                    };
                    AddPartInstance(imported, publishEvent: true);
                }
            }
        }

        public void ReturnToInventory(string instanceId, string partDataId, string hiddenTraitId)
        {
            if (string.IsNullOrWhiteSpace(instanceId))
            {
                return;
            }

            if (instanceLookup.TryGetValue(instanceId, out PartInstance existing))
            {
                existing.IsPlacedInWorkshop = false;
                existing.ResetSimulationState();
                PublishInventoryChanged();
                return;
            }

            if (partCatalog != null)
            {
                PartDataSO data = partCatalog.GetById(partDataId);
                if (data != null)
                {
                    HiddenTraitSO trait = traitCatalog != null ? traitCatalog.GetById(hiddenTraitId) : null;
                    PartInstance restored = new PartInstance(instanceId, data, trait, fromBlackMarket: trait != null, pricePaid: 0)
                    {
                        IsPlacedInWorkshop = false
                    };
                    AddPartInstance(restored, publishEvent: true);
                }
            }
        }

        public void ReleaseAllPlacedParts()
        {
            bool changed = false;
            for (int i = 0; i < ownedParts.Count; i++)
            {
                if (ownedParts[i].IsPlacedInWorkshop)
                {
                    ownedParts[i].IsPlacedInWorkshop = false;
                    ownedParts[i].ResetSimulationState();
                    changed = true;
                }
            }

            if (changed)
            {
                PublishInventoryChanged();
            }
        }

        private void OnDefectCueTriggered(DefectCueTriggeredEvent evt)
        {
            PartInstance inst = GetInstance(evt.InstanceId);
            if (inst != null && !inst.IsTraitDiscovered)
            {
                inst.MarkTraitDiscovered();
                PublishInventoryChanged();
            }
        }

        private void PublishInventoryChanged()
        {
            EventBus.Publish(new InventoryChangedEvent(ownedParts.Count, GetAvailableCount()));
        }

        private string GenerateInstanceId()
        {
            string id;
            do
            {
                id = $"inv_{nextInstanceCounter++:0000}";
            }
            while (instanceLookup.ContainsKey(id));
            return id;
        }
    }
}
