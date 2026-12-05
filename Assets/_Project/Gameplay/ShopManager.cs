using System;
using System.Collections.Generic;
using ITGI.Core;
using ITGI.Data;
using ITGI.Gameplay.Economy;
using UnityEngine;

namespace ITGI.Gameplay
{
    public enum ShopVendorType
    {
        HardwareStore = 0,
        BlackMarket = 1
    }

    [Serializable]
    public class BlackMarketOffer
    {
        public string offerId;
        public PartDataSO partData;
        public int originalPrice;
        public int discountedPrice;
        public float discountPercent;
        public bool isSold;
    }

    /// <summary>
    /// Handles part purchasing from Hardware Store (100% price, guaranteed defect-free)
    /// versus Black Market (40%–60% discount, rolls a HiddenTraitSO from TraitCatalogSO).
    /// </summary>
    public class ShopManager : MonoBehaviour
    {
        public const float MinBlackMarketDiscount = 0.40f;
        public const float MaxBlackMarketDiscount = 0.60f;

        [Header("References")]
        [SerializeField] private PartCatalogSO partCatalog;
        [SerializeField] private TraitCatalogSO traitCatalog;
        [SerializeField] private InventoryManager inventoryManager;
        [SerializeField] private EconomyManager economyManager;
        [SerializeField] private HeatManager heatManager;

        [Header("Starting Funds")]
        [SerializeField] private int startingMoney = 500;
        [SerializeField] private int blackMarketStockSize = 8;

        [Header("Audio")]
        [SerializeField] private AudioSource sfxSource;
        [SerializeField] private AudioClip purchaseSfx;

        private readonly List<BlackMarketOffer> blackMarketOffers = new List<BlackMarketOffer>();
        private int currentMoney;
        private int offerCounter = 1;

        public int CurrentMoney => economyManager != null ? economyManager.CurrentMoney : currentMoney;
        public PartCatalogSO PartCatalog => partCatalog;
        public TraitCatalogSO TraitCatalog => traitCatalog;
        public InventoryManager InventoryManager => inventoryManager;
        public IReadOnlyList<BlackMarketOffer> BlackMarketOffers => blackMarketOffers;

        private void Awake()
        {
            if (inventoryManager == null)
            {
                inventoryManager = GetComponent<InventoryManager>();
            }

            if (economyManager == null)
            {
                economyManager = GetComponent<EconomyManager>();
            }

            if (heatManager == null)
            {
                heatManager = GetComponent<HeatManager>();
            }

            currentMoney = Mathf.Max(0, startingMoney);
            if (partCatalog != null && blackMarketOffers.Count == 0)
            {
                RefreshBlackMarketDeals();
            }
        }

        public void ConfigureReferences(
            PartCatalogSO parts,
            TraitCatalogSO traits,
            InventoryManager inventory,
            AudioSource audioSource,
            AudioClip buySfx,
            int initialFunds = 500,
            EconomyManager economy = null,
            HeatManager heat = null)
        {
            partCatalog = parts;
            traitCatalog = traits;
            inventoryManager = inventory;
            economyManager = economy;
            heatManager = heat;
            sfxSource = audioSource;
            purchaseSfx = buySfx;
            startingMoney = Mathf.Max(0, initialFunds);
            currentMoney = startingMoney;
        }

        public void SetMoney(int amount)
        {
            if (economyManager != null)
            {
                economyManager.SetMoney(amount);
                return;
            }

            int prev = currentMoney;
            currentMoney = Mathf.Max(0, amount);
            if (prev != currentMoney)
            {
                EventBus.Publish(new MoneyChangedEvent(prev, currentMoney));
            }
        }

        public void AddMoney(int delta)
        {
            if (economyManager != null)
            {
                economyManager.AddMoney(delta);
                return;
            }

            SetMoney(currentMoney + delta);
        }

        public int GetHardwarePrice(PartDataSO partData)
        {
            if (partData == null) return 0;
            float mult = heatManager != null ? heatManager.GetHardwarePriceMultiplier() : 1f;
            return Mathf.Max(1, Mathf.RoundToInt(partData.BasePrice * mult));
        }

        public static int CalculateDiscountedPrice(int basePrice, float discountPercent)
        {
            float clamped = Mathf.Clamp(discountPercent, MinBlackMarketDiscount, MaxBlackMarketDiscount);
            int price = Mathf.RoundToInt(basePrice * (1f - clamped));
            return Mathf.Max(1, price);
        }

        public void RefreshBlackMarketDeals(int count = -1, int? seed = null)
        {
            blackMarketOffers.Clear();
            if (partCatalog == null || partCatalog.Count == 0)
            {
                return;
            }

            int targetCount = count > 0 ? count : Mathf.Min(blackMarketStockSize, partCatalog.Count);
            System.Random rng = seed.HasValue ? new System.Random(seed.Value) : new System.Random();

            List<PartDataSO> pool = new List<PartDataSO>(partCatalog.Parts);
            for (int i = pool.Count - 1; i > 0; i--)
            {
                int swapIdx = rng.Next(i + 1);
                PartDataSO tmp = pool[i];
                pool[i] = pool[swapIdx];
                pool[swapIdx] = tmp;
            }

            int created = Mathf.Min(targetCount, pool.Count);
            for (int i = 0; i < created; i++)
            {
                PartDataSO part = pool[i];
                if (part == null)
                {
                    continue;
                }

                float discount = MinBlackMarketDiscount + (float)rng.NextDouble() * (MaxBlackMarketDiscount - MinBlackMarketDiscount);
                blackMarketOffers.Add(new BlackMarketOffer
                {
                    offerId = $"bm_{offerCounter++:000}",
                    partData = part,
                    originalPrice = part.BasePrice,
                    discountPercent = discount,
                    discountedPrice = CalculateDiscountedPrice(part.BasePrice, discount),
                    isSold = false
                });
            }
        }

        public bool TryBuyFromHardwareStore(PartDataSO partData, out PartInstance purchased)
        {
            purchased = null;
            if (partData == null || inventoryManager == null)
            {
                return false;
            }

            int price = GetHardwarePrice(partData);
            if (CurrentMoney < price)
            {
                EventBus.Publish(new WorkshopNotificationEvent($"เงินไม่พอ! ต้องการ ฿{price} (มี ฿{CurrentMoney})", isWarning: true));
                return false;
            }

            int prevMoney = CurrentMoney;
            if (economyManager != null)
            {
                economyManager.TrySpend(price);
            }
            else
            {
                currentMoney -= price;
                EventBus.Publish(new MoneyChangedEvent(prevMoney, currentMoney));
            }

            purchased = inventoryManager.CreateAndAddPart(
                partData,
                hiddenTrait: null,
                fromBlackMarket: false,
                pricePaid: price);

            PlayPurchaseSfx();
            EventBus.Publish(new PartPurchasedEvent(purchased.InstanceId, partData.PartId, price, false, CurrentMoney));
            EventBus.Publish(new WorkshopNotificationEvent($"สั่งซื้อ {partData.DisplayName} (ร้านมาตรฐาน) ราคา ฿{price} แล้ว"));
            return true;
        }

        public bool TryBuyFromBlackMarket(
            PartDataSO partData,
            out PartInstance purchased,
            float? discountOverride = null,
            System.Random rng = null)
        {
            purchased = null;
            if (partData == null || inventoryManager == null)
            {
                return false;
            }

            float discount = discountOverride.HasValue
                ? Mathf.Clamp(discountOverride.Value, MinBlackMarketDiscount, MaxBlackMarketDiscount)
                : MinBlackMarketDiscount + (float)(rng != null ? rng.NextDouble() : UnityEngine.Random.value) * (MaxBlackMarketDiscount - MinBlackMarketDiscount);

            int price = CalculateDiscountedPrice(partData.BasePrice, discount);
            if (CurrentMoney < price)
            {
                EventBus.Publish(new WorkshopNotificationEvent($"เงินไม่พอ! ต้องการ ฿{price} (มี ฿{CurrentMoney})", isWarning: true));
                return false;
            }

            HiddenTraitSO rolledTrait = traitCatalog != null
                ? traitCatalog.RollRandomTraitForCategory(partData.Category, rng)
                : null;

            int prevMoney = CurrentMoney;
            if (economyManager != null)
            {
                economyManager.TrySpend(price);
            }
            else
            {
                currentMoney -= price;
                EventBus.Publish(new MoneyChangedEvent(prevMoney, currentMoney));
            }

            purchased = inventoryManager.CreateAndAddPart(
                partData,
                hiddenTrait: rolledTrait,
                fromBlackMarket: true,
                pricePaid: price);

            PlayPurchaseSfx();
            EventBus.Publish(new PartPurchasedEvent(purchased.InstanceId, partData.PartId, price, true, CurrentMoney));
            EventBus.Publish(new WorkshopNotificationEvent($"สั่งซื้อ {partData.DisplayName} (ตลาดมืด -{Mathf.RoundToInt(discount * 100f)}%) ราคา ฿{price} — ไม่มีประกัน!"));
            return true;
        }

        public bool TryBuyBlackMarketOffer(string offerId, out PartInstance purchased, System.Random rng = null)
        {
            purchased = null;
            if (string.IsNullOrWhiteSpace(offerId))
            {
                return false;
            }

            BlackMarketOffer offer = null;
            for (int i = 0; i < blackMarketOffers.Count; i++)
            {
                if (blackMarketOffers[i].offerId == offerId)
                {
                    offer = blackMarketOffers[i];
                    break;
                }
            }

            if (offer == null || offer.isSold || offer.partData == null)
            {
                return false;
            }

            if (!TryBuyFromBlackMarket(offer.partData, out purchased, offer.discountPercent, rng))
            {
                return false;
            }

            offer.isSold = true;
            return true;
        }

        private void PlayPurchaseSfx()
        {
            if (sfxSource != null && purchaseSfx != null)
            {
                sfxSource.PlayOneShot(purchaseSfx, 0.85f);
            }
        }
    }
}
