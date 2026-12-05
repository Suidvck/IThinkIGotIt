using System;
using ITGI.Data;
using UnityEngine;

namespace ITGI.Gameplay
{
    /// <summary>
    /// Runtime owned part instance wrapping PartDataSO + optional HiddenTraitSO (rolled at Black Market)
    /// plus observable runtime wear, heat, and bolt looseness state.
    /// </summary>
    [Serializable]
    public class PartInstance
    {
        [SerializeField] private string instanceId;
        [SerializeField] private PartDataSO partData;
        [SerializeField] private HiddenTraitSO hiddenTrait;
        [SerializeField] private bool isFromBlackMarket;
        [SerializeField] private int purchasePrice;
        [SerializeField] private bool isTraitDiscovered;
        [SerializeField] private bool isPlacedInWorkshop;
        [SerializeField] private float currentHeat;
        [SerializeField] private float currentLooseness;
        [SerializeField] private float currentWear;

        public string InstanceId => instanceId;
        public PartDataSO PartData => partData;
        public string PartDataId => partData != null ? partData.PartId : string.Empty;
        public HiddenTraitSO HiddenTrait => hiddenTrait;
        public string HiddenTraitId => hiddenTrait != null ? hiddenTrait.TraitId : null;
        public bool HasHiddenTrait => hiddenTrait != null && hiddenTrait.TraitType != HiddenTraitType.None;
        public bool IsFromBlackMarket => isFromBlackMarket;
        public int PurchasePrice => purchasePrice;
        public bool IsTraitDiscovered => isTraitDiscovered;
        public bool IsPlacedInWorkshop
        {
            get => isPlacedInWorkshop;
            set => isPlacedInWorkshop = value;
        }

        public float CurrentHeat
        {
            get => currentHeat;
            set => currentHeat = Mathf.Clamp01(value);
        }

        public float CurrentLooseness
        {
            get => currentLooseness;
            set => currentLooseness = Mathf.Clamp01(value);
        }

        public float CurrentWear
        {
            get => currentWear;
            set => currentWear = Mathf.Clamp01(value);
        }

        public PartInstance(
            string id,
            PartDataSO data,
            HiddenTraitSO trait = null,
            bool fromBlackMarket = false,
            int pricePaid = 0)
        {
            instanceId = id;
            partData = data;
            hiddenTrait = trait;
            isFromBlackMarket = fromBlackMarket;
            purchasePrice = Mathf.Max(0, pricePaid);
            isTraitDiscovered = false;
            isPlacedInWorkshop = false;
            currentHeat = 0f;
            currentLooseness = 0f;
            currentWear = 0f;
        }

        public void MarkTraitDiscovered()
        {
            if (HasHiddenTrait)
            {
                isTraitDiscovered = true;
            }
        }

        public void ResetSimulationState()
        {
            currentHeat = 0f;
            currentLooseness = 0f;
        }

        public string GetDisplayLabel()
        {
            string baseName = partData != null ? partData.DisplayName : instanceId;
            if (!isFromBlackMarket)
            {
                return baseName;
            }

            if (isTraitDiscovered && hiddenTrait != null)
            {
                return $"{baseName} [{hiddenTrait.DisplayName}]";
            }

            return $"{baseName} [Black Market]";
        }
    }
}
