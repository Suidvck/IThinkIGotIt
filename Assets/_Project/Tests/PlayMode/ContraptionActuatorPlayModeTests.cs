using System.Collections;
using ITGI.BuildSystem;
using ITGI.Core;
using ITGI.Data;
using ITGI.Gameplay;
using ITGI.Simulation.Actuators;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace ITGI.Tests.PlayMode
{
    /// <summary>
    /// PlayMode coverage for the 6 new non-vehicle contraption parts: the fan really blows objects away,
    /// the saw spins up, the rocket thrusts along its +Y axis with flame VFX, the lamp toggles its light,
    /// and the new 4th shelf rack serves real Hold-LMB draggable parts.
    /// </summary>
    public class ContraptionActuatorPlayModeTests
    {
        [UnityTest]
        public IEnumerator ContraptionActuators_FanSawRocketAndLamp_ReallyWork()
        {
            AsyncOperation loadOp = SceneManager.LoadSceneAsync("Vehicle_Sandbox", LoadSceneMode.Single);
            Assert.IsNotNull(loadOp);
            while (!loadOp.isDone)
            {
                yield return null;
            }

            yield return null;

            WorkshopController workshop = Object.FindFirstObjectByType<WorkshopController>();
            Assert.IsNotNull(workshop);
            PartCatalogSO catalog = workshop.PartCatalog;
            Assert.IsNotNull(catalog);
            Assert.AreEqual(33, catalog.Count);

            // --- 1. Giant fan: rotor spins and wind physically pushes a nearby rigidbody ---
            PartDataSO fanData = catalog.GetById("fan_blade");
            GameObject fan = Object.Instantiate(fanData.Prefab, new Vector3(0f, 12f, 0f), Quaternion.identity);
            FanActuator fanActuator = fan.GetComponent<FanActuator>();
            Assert.IsNotNull(fanActuator, "Fan prefab must carry FanActuator.");
            fanActuator.OnSimulationStart(120f);

            GameObject windTarget = new GameObject("WindPushTarget");
            // Upright SM_FanBlade stands in the XY plane and blows forward along +Z.
            windTarget.transform.position = fan.transform.position + Vector3.forward * 2.0f;
            Rigidbody targetBody = windTarget.AddComponent<Rigidbody>();
            targetBody.mass = 4f;
            targetBody.useGravity = false;
            BoxCollider targetCollider = windTarget.AddComponent<BoxCollider>();
            targetCollider.size = Vector3.one * 0.6f;
            float targetStartZ = windTarget.transform.position.z;

            Quaternion rotorBefore = fanActuator.Rotor.rotation;
            fanActuator.Activate(1f);
            int maxWindPushes = 0;
            for (int i = 0; i < 12; i++)
            {
                yield return new WaitForFixedUpdate();
                maxWindPushes = Mathf.Max(maxWindPushes, fanActuator.WindPushCount);
            }

            Assert.Greater(fanActuator.CurrentRpm, 100f, "Fan rotor must spin while switched on.");
            Assert.Greater(Quaternion.Angle(rotorBefore, fanActuator.Rotor.rotation), 10f, "Fan rotor must visibly rotate.");
            Assert.Greater(maxWindPushes, 0, "Fan must find and blow nearby rigidbodies.");
            Assert.Greater(windTarget.transform.position.z, targetStartZ + 0.05f, "Fan wind must physically push objects forward (+Z).");
            fanActuator.Activate(0f);
            Object.Destroy(fan);
            Object.Destroy(windTarget);

            // --- 2. Circular saw: spins up to high RPM ---
            PartDataSO sawData = catalog.GetById("saw_blade");
            GameObject saw = Object.Instantiate(sawData.Prefab, new Vector3(0f, 12f, 4f), Quaternion.identity);
            SawActuator sawActuator = saw.GetComponent<SawActuator>();
            Assert.IsNotNull(sawActuator, "Saw prefab must carry SawActuator.");
            sawActuator.OnSimulationStart(120f);
            Quaternion bladeBefore = sawActuator.Blade.rotation;
            sawActuator.Activate(1f);
            for (int i = 0; i < 20; i++)
            {
                yield return new WaitForFixedUpdate();
            }

            Assert.IsTrue(sawActuator.IsSpinning, "Saw blade must spin while switched on.");
            Assert.Greater(sawActuator.CurrentRpm, 500f, "Saw must reach a high RPM.");
            Assert.Greater(Quaternion.Angle(bladeBefore, sawActuator.Blade.rotation), 5f, "Saw blade must visually rotate.");
            sawActuator.Activate(0f);
            Object.Destroy(saw);

            // --- 3. DIY rocket: thrusts along its own +Y with flame VFX ---
            PartDataSO rocketData = catalog.GetById("rocket_thruster");
            GameObject rocket = Object.Instantiate(rocketData.Prefab, new Vector3(0f, 20f, 8f), Quaternion.identity);
            RocketThrusterActuator rocketActuator = rocket.GetComponent<RocketThrusterActuator>();
            Assert.IsNotNull(rocketActuator, "Rocket prefab must carry RocketThrusterActuator.");
            Rigidbody rocketBody = rocket.GetComponent<Rigidbody>();
            rocketBody.isKinematic = false;
            rocketBody.useGravity = false;
            rocketBody.constraints = RigidbodyConstraints.FreezeRotation;
            rocketActuator.OnSimulationStart(120f);

            float startY = rocket.transform.position.y;
            rocketActuator.Activate(1f);
            for (int i = 0; i < 25; i++)
            {
                yield return new WaitForFixedUpdate();
            }

            Assert.IsTrue(rocketActuator.IsFiring, "Rocket must report firing state.");
            Assert.Greater(rocketActuator.LastThrustMagnitude, 100f, "Rocket must produce real thrust force.");
            Assert.Greater(rocket.transform.position.y, startY + 0.2f, "Rocket thrust must push the part upward along +Y.");
            Assert.IsNotNull(rocketActuator.FlameVfx, "Rocket needs a flame particle system.");
            Assert.IsTrue(rocketActuator.FlameVfx.isPlaying, "Flame VFX must play while firing.");
            rocketActuator.Activate(0f);
            yield return null;
            Object.Destroy(rocket);

            // --- 4. Workshop lamp: Point Light + glowing bulb toggle ---
            PartDataSO lampData = catalog.GetById("lamp_bulb");
            GameObject lamp = Object.Instantiate(lampData.Prefab, new Vector3(0f, 12f, -4f), Quaternion.identity);
            LampActuator lampActuator = lamp.GetComponent<LampActuator>();
            Assert.IsNotNull(lampActuator, "Lamp prefab must carry LampActuator.");
            Assert.IsNotNull(lampActuator.LampLight, "Lamp needs a Point Light.");
            lampActuator.OnSimulationStart(120f);
            Assert.IsFalse(lampActuator.IsLightOn);
            Assert.IsFalse(lampActuator.LampLight.enabled);

            lampActuator.Activate(1f);
            yield return null;
            Assert.IsTrue(lampActuator.IsLightOn, "Lamp must switch on.");
            Assert.IsTrue(lampActuator.LampLight.enabled, "Point Light must enable.");
            Assert.Greater(lampActuator.LampLight.intensity, 0.5f);

            lampActuator.Activate(0f);
            yield return null;
            lampActuator.Activate(1f);
            yield return null;
            Assert.IsFalse(lampActuator.IsLightOn, "Lamp must switch off on the next press.");
            Assert.GreaterOrEqual(lampActuator.ToggleCount, 2);

            Object.Destroy(lamp);
        }

        [UnityTest]
        public IEnumerator FourthShelfRack_ServesContraptionParts_WithHoldLmbDrag()
        {
            AsyncOperation loadOp = SceneManager.LoadSceneAsync("Vehicle_Sandbox", LoadSceneMode.Single);
            Assert.IsNotNull(loadOp);
            while (!loadOp.isDone)
            {
                yield return null;
            }

            yield return null;

            WorkshopController workshop = Object.FindFirstObjectByType<WorkshopController>();
            PhysicsPartCarrier carrier = Object.FindFirstObjectByType<PhysicsPartCarrier>();
            Assert.IsNotNull(workshop);
            Assert.IsNotNull(carrier);

            ShelfPartPickup[] shelves = Object.FindObjectsByType<ShelfPartPickup>(FindObjectsSortMode.None);
            Assert.AreEqual(33, shelves.Length, "5 racks x 6-7 bays must all hold physical parts.");

            ShelfPartPickup fanShelf = null;
            for (int i = 0; i < shelves.Length; i++)
            {
                if (shelves[i].PartId == "fan_blade") fanShelf = shelves[i];
            }

            Assert.IsNotNull(fanShelf, "Fan blade must sit on the 4th shelf rack.");
            Assert.IsTrue(fanShelf.HasPartOnShelf, "Fan blade must rest physically on the shelf.");

            Transform racksRoot = null;
            foreach (Transform t in Object.FindObjectsByType<Transform>(FindObjectsSortMode.None))
            {
                if (t.name == "PartShelfRacks") racksRoot = t;
            }

            Assert.IsNotNull(racksRoot);
            Assert.AreEqual(5, racksRoot.childCount);

            Assert.IsTrue(workshop.GrabLoosePart(fanShelf.CurrentShelfPart, GrabInputMode.HoldLeftMouse, trackLiveMouseButton: false),
                "Hold-LMB must drag the fan blade off the new shelf rack.");
            yield return null;

            Assert.IsTrue(carrier.IsCarrying);
            Assert.AreEqual("fan_blade", carrier.CarriedPartData.PartId);
            Assert.IsTrue(fanShelf.GetInteractPrompt(workshop).Contains("ใบพัดพัดลมยักษ์"),
                $"Thai shelf prompt must name the fan blade, got: {fanShelf.GetInteractPrompt(workshop)}");
            Assert.IsTrue(carrier.GetCarryPromptText().Contains("หมุน"), "Thai carry prompt must stay localized.");
        }
    }
}
