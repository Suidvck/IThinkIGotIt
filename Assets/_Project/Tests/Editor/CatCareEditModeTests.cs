using System.IO;
using ITGI.Core;
using ITGI.Gameplay.Cat;
using ITGI.Gameplay.Economy;
using NUnit.Framework;
using UnityEngine;

namespace ITGI.Tests.Editor
{
    /// <summary>
    /// Cat_Care_Route_Events_And_CoverUp_v1 §E (EditMode): start stats, the health gate on fatness,
    /// the daily routine table, the vet trip at 0 health, the delivery bonus curve and save/load.
    /// </summary>
    public class CatCareEditModeTests
    {
        private GameObject host;
        private EconomyManager economy;
        private CatCareManager cat;

        [SetUp]
        public void SetUp()
        {
            EventBus.ClearAll();

            host = new GameObject("CatCareTestHost");
            economy = host.AddComponent<EconomyManager>();
            economy.Configure(initialMoney: 500, initialReputation: 50, weeklyRent: 250);

            cat = host.AddComponent<CatCareManager>();
            cat.SuppressSaving = true;
            cat.ConfigureReferences(economy, null, null, null, null, null, "ส้ม");
            cat.ResetToStartValues();
        }

        [TearDown]
        public void TearDown()
        {
            EventBus.ClearAll();
            if (host != null) Object.DestroyImmediate(host);
        }

        [Test]
        public void CatCare_StartsAsSickStray_WithSpecValues()
        {
            Assert.AreEqual(25, cat.Health);
            Assert.AreEqual(32, cat.Fatness);
            Assert.AreEqual(40, cat.Mood);
            Assert.IsTrue(cat.IsSick, "The stray starts sick until dewormed.");
            Assert.AreEqual("ส้ม", cat.CatName);
            Assert.IsTrue(cat.RidesAlong, "Riding along defaults to on (§B4).");
            Assert.AreEqual(1f, cat.VisualScale, 0.02f);
        }

        [Test]
        public void FeedingWhileWeakOrSick_DoesNotAddFatness()
        {
            int fatnessBefore = cat.Fatness;

            Assert.IsTrue(cat.Feed(CatFoodTier.CheapDry));
            Assert.AreEqual(fatnessBefore, cat.Fatness, "Health 25 + sick means the cat cannot get fatter yet.");
            Assert.Greater(cat.Health, 25, "The food still heals.");

            cat.GiveDewormer();
            Assert.IsFalse(cat.IsSick, "Dewormer cures the stray.");

            // Still under 70 health, so still no fatness.
            Assert.IsTrue(cat.Feed(CatFoodTier.PremiumWet));
            Assert.AreEqual(fatnessBefore, cat.Fatness, "Fatness only starts above 70 health.");
        }

        [Test]
        public void DailyRoutine_RewardsFeedingAndPlay_PunishesNeglect()
        {
            // Fed + played: +3 health, +2 fatness, +5 mood (then the -8 overnight mood and the sickness gate).
            cat.ResetToStartValues();
            cat.Feed(CatFoodTier.Dewormer);   // health 50, not sick
            cat.Feed(CatFoodTier.PremiumWet); // health 60
            cat.Feed(CatFoodTier.PremiumWet); // health 70 -> fatness can grow now
            cat.Play();

            int healthBefore = cat.Health;
            int fatnessBefore = cat.Fatness;
            int moodBefore = cat.Mood;

            cat.TickNewDay();

            Assert.AreEqual(Mathf.Clamp(healthBefore + 3 + (moodBefore >= 60 ? 2 : 0), 0, 100), cat.Health,
                "Fed + played gives +3 health (+2 when the cat is content).");
            Assert.AreEqual(Mathf.Clamp(fatnessBefore + 2, 0, 100), cat.Fatness, "Fed + played gives +2 fatness.");

            // Now a day with no food at all. A content cat (mood >= 60) still gets the +2 overnight health bonus.
            int h2 = cat.Health;
            int f2 = cat.Fatness;
            int m2 = cat.Mood;
            cat.TickNewDay();

            int expectedHealth = Mathf.Clamp(h2 - 8 + (m2 >= 60 ? 2 : 0), 0, 100);
            Assert.AreEqual(expectedHealth, cat.Health, "No food = -8 health (+2 when the cat is content).");
            Assert.AreEqual(Mathf.Clamp(f2 - 4, 0, 100), cat.Fatness, "No food = -4 fatness.");
            Assert.Less(cat.Mood, m2, "No food drops the mood.");
        }

        [Test]
        public void ZeroHealth_SendsCatToVet_Charges120_AndComesBackAt45()
        {
            cat.ResetToStartValues();
            int moneyBefore = economy.CurrentMoney;

            // Starve it until the vet takes over (the vet resets health to 45, so stop at the first bill).
            int vetTrips = 0;
            for (int i = 0; i < 20; i++)
            {
                int before = economy.CurrentMoney + economy.CurrentDebt;
                cat.TickNewDay();
                int after = economy.CurrentMoney + economy.CurrentDebt;
                if (before - after >= CatCareManager.VetBill)
                {
                    vetTrips++;
                    break;
                }
            }

            Assert.AreEqual(1, vetTrips, "The vet must be called exactly once.");
            Assert.AreEqual(CatCareManager.VetReturnHealth, cat.Health, "The vet returns the cat at 45 health.");
            Assert.Less(economy.CurrentMoney + economy.CurrentDebt, moneyBefore, "The vet bill is actually charged.");
            Assert.AreEqual(moneyBefore - 120, economy.CurrentMoney + economy.CurrentDebt,
                "Vet bill is ฿120 (cash or debt).");
        }

        [Test]
        public void DeliveryBonusCurve_IsZeroAt50_AndTenPercentAt100()
        {
            Assert.AreEqual(0, BonusAt(50));
            Assert.AreEqual(5, BonusAt(75));
            Assert.AreEqual(10, BonusAt(100));
            Assert.AreEqual(10, BonusAt(120), "The bonus clamps at +10%.");
            Assert.AreEqual(0, BonusAt(40), "Below 50 fatness there is no bonus.");
        }

        private int BonusAt(int fatness)
        {
            CatCareManager.CatSaveData data = cat.ToSaveData();
            data.fatness = fatness;
            data.health = 100;
            data.isSick = false;
            cat.ApplySaveData(data);
            return cat.DeliveryBonusPercent;
        }

        [Test]
        public void SaveAndLoad_KeepsStats()
        {
            cat.SuppressSaving = false;
            string path = SaveSystem.ResolvePath(CatCareManager.SaveFileName);
            if (File.Exists(path)) File.Delete(path);

            cat.ResetToStartValues();
            cat.GiveDewormer();
            cat.Feed(CatFoodTier.PremiumWet);
            int health = cat.Health;
            int fatness = cat.Fatness;
            int mood = cat.Mood;

            CatCareManager reloaded = new GameObject("ReloadedCat").AddComponent<CatCareManager>();
            reloaded.SuppressSaving = true;
            reloaded.ConfigureReferences(economy, null, null, null, null, null, "ส้ม");
            reloaded.Load();

            Assert.AreEqual(health, reloaded.Health);
            Assert.AreEqual(fatness, reloaded.Fatness);
            Assert.AreEqual(mood, reloaded.Mood);
            Assert.IsFalse(reloaded.IsSick);

            Object.DestroyImmediate(reloaded.gameObject);
            if (File.Exists(path)) File.Delete(path);
        }
    }
}
