using System.Collections;
using ITGI.BuildSystem;
using ITGI.Core;
using ITGI.Gameplay;
using ITGI.Simulation;
using ITGI.Simulation.Actuators;
using ITGI.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace ITGI.Tests.PlayMode
{
    /// <summary>
    /// Regression tests for the 3 user-reported bugs:
    /// 1. Interact prompt pill must hug the bottom edge, shrink-wrap its Thai text and stay hidden while idle.
    /// 2. The Starter Car must drive on flat ground without bouncing itself into the air or flipping.
    /// 3. Starter Car parts must sit flush (no interpenetration) after the SM_DriverSeat reimport.
    /// </summary>
    public class VehicleStabilityAndHudFixTests
    {
        [UnityTest]
        public IEnumerator InteractPrompt_SitsAtBottomEdge_ShrinkWrapsAndHidesWhenIdle()
        {
            AsyncOperation loadOp = SceneManager.LoadSceneAsync("Vehicle_Sandbox", LoadSceneMode.Single);
            Assert.IsNotNull(loadOp);
            while (!loadOp.isDone)
            {
                yield return null;
            }

            yield return null;

            DiegeticWorkshopHUD hud = Object.FindFirstObjectByType<DiegeticWorkshopHUD>();
            Assert.IsNotNull(hud, "DiegeticWorkshopHUD must exist.");

            RectTransform rt = hud.InteractPromptRect;
            Assert.IsNotNull(rt, "InteractPromptRoot RectTransform must be wired.");
            Assert.AreEqual(0f, rt.anchorMin.y, 0.001f, "Prompt must anchor to the bottom edge (anchorMin.y = 0).");
            Assert.AreEqual(0f, rt.anchorMax.y, 0.001f, "Prompt must anchor to the bottom edge (anchorMax.y = 0).");
            Assert.AreEqual(0.5f, rt.anchorMin.x, 0.001f);
            Assert.AreEqual(0.5f, rt.anchorMax.x, 0.001f);
            Assert.AreEqual(0f, rt.pivot.y, 0.001f, "Prompt pivot must sit on its own bottom edge.");
            Assert.AreEqual(0f, rt.pivot.x, 0.5f);
            Assert.AreEqual(26f, rt.anchoredPosition.y, 0.5f, "Prompt must float ~26 px above the bottom edge.");
            Assert.AreEqual(0f, rt.anchoredPosition.x, 0.5f, "Prompt must stay horizontally centered.");

            ContentSizeFitter fitter = rt.GetComponent<ContentSizeFitter>();
            Assert.IsNotNull(fitter, "Prompt needs a ContentSizeFitter so the pill shrink-wraps the text.");
            Assert.AreEqual(ContentSizeFitter.FitMode.PreferredSize, fitter.horizontalFit);
            Assert.AreEqual(ContentSizeFitter.FitMode.PreferredSize, fitter.verticalFit);

            HorizontalLayoutGroup layout = rt.GetComponent<HorizontalLayoutGroup>();
            Assert.IsNotNull(layout, "Prompt needs a HorizontalLayoutGroup for the padded auto-size pill.");
            Assert.AreEqual(24, layout.padding.left);
            Assert.AreEqual(24, layout.padding.right);
            Assert.AreEqual(10, layout.padding.top);
            Assert.AreEqual(10, layout.padding.bottom);

            Image bg = rt.GetComponent<Image>();
            Assert.IsNotNull(bg);
            Assert.Less(bg.color.a, 0.9f, "Prompt background must be lighter (alpha ~0.72) so it does not block the view.");

            // Auto-sized: enlarged in v0.2.2 (20px font, 24/10 padding) while still compact instead of spanning the screen.
            yield return null;
            Assert.Less(rt.rect.width, 720f, $"Prompt must shrink-wrap its text instead of spanning the screen (width={rt.rect.width:F0}).");
            Assert.Less(rt.rect.height, 64f, $"Prompt must stay a slim single-line pill (height={rt.rect.height:F0}).");

            // Idle in the workshop with a car spawned and nothing aimed at -> the bar stays hidden.
            WorkshopController workshop = Object.FindFirstObjectByType<WorkshopController>();
            Assert.IsNotNull(workshop);
            Assert.IsTrue(workshop.SpawnStarterCar());
            yield return null;
            yield return null;

            Assert.IsFalse(hud.IsInteractPromptVisible, "Prompt bar must hide while walking around without aiming at anything.");
            Assert.IsTrue(string.IsNullOrEmpty(hud.CurrentPromptText), "Idle prompt text must be empty.");
        }

        [UnityTest]
        public IEnumerator StarterCar_DriveOnFlatGround_StaysLevelWithoutSelfBouncing()
        {
            AsyncOperation loadOp = SceneManager.LoadSceneAsync("Vehicle_Sandbox", LoadSceneMode.Single);
            Assert.IsNotNull(loadOp);
            while (!loadOp.isDone)
            {
                yield return null;
            }

            yield return null;

            WorkshopController workshop = Object.FindFirstObjectByType<WorkshopController>();
            BuildManager buildManager = Object.FindFirstObjectByType<BuildManager>();
            SimulationManager simManager = Object.FindFirstObjectByType<SimulationManager>();
            LocalInputSource localInput = Object.FindFirstObjectByType<LocalInputSource>();

            Assert.IsNotNull(workshop);
            Assert.IsNotNull(buildManager);
            Assert.IsNotNull(simManager);
            Assert.IsNotNull(localInput);

            buildManager.InputEnabled = false;
            Assert.IsTrue(workshop.SpawnStarterCar());
            yield return null;

            workshop.ToggleBuildSimulate();
            yield return null;
            Assert.AreEqual(WorkshopMode.Simulate, simManager.CurrentMode);
            Assert.IsTrue(workshop.IsSeated, "Drive mode must auto-board the driver seat.");

            ContraptionPart chassis = buildManager.GetPartById("starter_chassis");
            Assert.IsNotNull(chassis);
            Rigidbody chassisBody = chassis.GetComponent<Rigidbody>();
            Assert.IsNotNull(chassisBody);

            // Fix 2a: every non-wheel collider pair on the same contraption must ignore each other.
            Assert.Greater(simManager.IgnoredSelfCollisionPairCount, 10,
                "All intra-contraption collider pairs must be ignored during Simulate (no self collision).");

            // Fix 2b: colliders may no longer pop apart with huge depenetration forces.
            Assert.LessOrEqual(chassisBody.maxDepenetrationVelocity, 2.5f,
                "maxDepenetrationVelocity must be capped to stop the car kicking itself into the air.");

            // Fix 2c: wheel suspension is balanced (damper ≈ 0.3 x spring, targetPosition 0.5, forceAppPointDistance 0.05).
            WheelActuator[] wheels = Object.FindObjectsByType<WheelActuator>(FindObjectsSortMode.None);
            Assert.GreaterOrEqual(wheels.Length, 4, "Starter Car must have 4 wheel actuators.");
            for (int i = 0; i < wheels.Length; i++)
            {
                WheelCollider wc = wheels[i].WheelCollider;
                Assert.IsNotNull(wc);
                JointSpring spring = wc.suspensionSpring;
                Assert.Greater(spring.damper, spring.spring * 0.24f, $"Wheel {wc.name} damper too soft -> bouncing.");
                Assert.Less(spring.damper, spring.spring * 0.40f, $"Wheel {wc.name} damper too stiff.");
                // Unity spring force = spring * (targetPosition - compression): a mid target (0.5) flips the
                // spring into a downward pull once the weight sags past it and rips the joints apart, so the
                // target must stay in the stable upper half.
                Assert.Greater(spring.targetPosition, 0.75f, $"Wheel {wc.name} suspension target must stay stable.");
                Assert.AreEqual(0.05f, wc.forceAppPointDistance, 0.01f);
                Assert.That(wc.suspensionDistance, Is.InRange(0.24f, 0.33f));
            }

            // Let the suspension settle on the flat proving-ground floor.
            for (int i = 0; i < 40; i++)
            {
                yield return new WaitForFixedUpdate();
            }

            float restY = chassis.transform.position.y;
            localInput.SetSimulatedAxis(InputBindings.Throttle, 1f);

            float minY = float.MaxValue;
            float maxY = float.MinValue;
            float maxAbsVerticalSpeed = 0f;
            float minUpDot = 1f;
            Vector3 startPos = chassis.transform.position;

            // 130 fixed steps (~2.6 s) keeps the buggy on the flat straightaway (z < 50 m), well before
            // the intentional speed bumps / ramps further down the proving ground.
            for (int i = 0; i < 130; i++)
            {
                yield return new WaitForFixedUpdate();
                Vector3 p = chassis.transform.position;
                minY = Mathf.Min(minY, p.y);
                maxY = Mathf.Max(maxY, p.y);
                maxAbsVerticalSpeed = Mathf.Max(maxAbsVerticalSpeed, Mathf.Abs(chassisBody.linearVelocity.y));
                minUpDot = Mathf.Min(minUpDot, Vector3.Dot(chassis.transform.up, Vector3.up));
            }

            localInput.ClearSimulatedInputs();

            float travelled = Vector3.Distance(chassis.transform.position, startPos);
            float finalSpeed = chassisBody.linearVelocity.magnitude;
            Assert.Greater(travelled, 8f, $"Starter Car must keep driving forward on flat ground (travelled={travelled:F2} m).");
            Assert.Greater(finalSpeed, 3f, $"Starter Car must still be rolling forward after several seconds (speed={finalSpeed:F2} m/s).");
            Assert.Less(chassis.transform.position.z, 50f, "Stability sampling must stay on the flat section (no obstacles).");
            Assert.Less(maxAbsVerticalSpeed, 1.5f,
                $"Car must not bounce itself into the air (peak |velocity.y|={maxAbsVerticalSpeed:F2} m/s).");
            Assert.Less(maxY - minY, 0.30f,
                $"Car ride height must stay stable while driving (height swing={maxY - minY:F3} m).");
            Assert.Less(Mathf.Abs(chassis.transform.position.y - restY), 0.25f);
            Assert.Greater(minUpDot, 0.70f, $"Car must not flip over while driving (min up·up={minUpDot:F2}).");
            Assert.IsFalse(float.IsNaN(minY) || float.IsNaN(maxY));

            workshop.ToggleBuildSimulate();
            yield return null;
            Assert.AreEqual(WorkshopMode.Build, simManager.CurrentMode);
            Assert.AreEqual(0, simManager.IgnoredSelfCollisionPairCount,
                "Leaving Simulate must restore intra-contraption collisions for build mode.");
        }

        [UnityTest]
        public IEnumerator StarterCar_PartsSitFlushWithoutInterpenetration()
        {
            AsyncOperation loadOp = SceneManager.LoadSceneAsync("Vehicle_Sandbox", LoadSceneMode.Single);
            Assert.IsNotNull(loadOp);
            while (!loadOp.isDone)
            {
                yield return null;
            }

            yield return null;

            WorkshopController workshop = Object.FindFirstObjectByType<WorkshopController>();
            BuildManager buildManager = Object.FindFirstObjectByType<BuildManager>();
            Assert.IsNotNull(workshop);
            Assert.IsNotNull(buildManager);

            Assert.IsTrue(workshop.SpawnStarterCar());
            yield return null;

            Bounds chassisBounds = GetPartBounds(buildManager, "starter_chassis");
            Bounds seatBounds = GetPartBounds(buildManager, "starter_seat");
            Bounds motorBounds = GetPartBounds(buildManager, "starter_motor");
            Bounds hornBounds = GetPartBounds(buildManager, "starter_horn");
            Bounds railLeftBounds = GetPartBounds(buildManager, "starter_rail_l");
            Bounds railRightBounds = GetPartBounds(buildManager, "starter_rail_r");
            Bounds frontLeftWheel = GetPartBounds(buildManager, "starter_fl");
            Bounds frontRightWheel = GetPartBounds(buildManager, "starter_fr");

            // Seat base sits flush on the deck (≤ 6 cm gap, no sinking into the plate).
            Assert.GreaterOrEqual(seatBounds.min.y, chassisBounds.max.y - 0.06f,
                $"Driver seat must sit on the chassis deck (seatMin={seatBounds.min.y:F3}, deckTop={chassisBounds.max.y:F3}).");
            Assert.IsFalse(Overlaps(seatBounds, chassisBounds, 0.02f), "Driver seat must not sink into the chassis deck.");
            Assert.IsFalse(Overlaps(seatBounds, motorBounds, 0.02f), "Rear motor must not intersect the driver seat.");
            Assert.IsFalse(Overlaps(seatBounds, hornBounds, 0.02f), "Headlight/horn pod must not intersect the driver seat.");
            Assert.IsFalse(Overlaps(chassisBounds, railLeftBounds, 0.02f), "Left rail must not sink into the chassis deck.");
            Assert.IsFalse(Overlaps(chassisBounds, railRightBounds, 0.02f), "Right rail must not sink into the chassis deck.");
            Assert.IsFalse(Overlaps(railRightBounds, frontRightWheel, 0.02f), "Wheels must clear the side rails.");
            Assert.IsFalse(Overlaps(railLeftBounds, frontLeftWheel, 0.02f), "Wheels must clear the side rails.");

            // Steering wheel column is centred on the seat (X symmetry within 1 cm).
            Assert.Less(Mathf.Abs(seatBounds.center.x), 0.01f, "Driver seat (and steering wheel) must be centred on X=0.");

            // Wheels reach the ground plane once the suspension compresses.
            Assert.Less(frontLeftWheel.min.y, 0.30f, "Front wheels must reach down to the ground.");
        }

        private static Bounds GetPartBounds(BuildManager buildManager, string instanceId)
        {
            ContraptionPart part = buildManager.GetPartById(instanceId);
            Assert.IsNotNull(part, $"Missing Starter Car part '{instanceId}'.");

            Renderer[] renderers = part.GetComponentsInChildren<Renderer>(true);
            Assert.Greater(renderers.Length, 0, $"Part '{instanceId}' must have renderers.");

            Bounds total = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++)
            {
                total.Encapsulate(renderers[i].bounds);
            }
            return total;
        }

        private static bool Overlaps(Bounds a, Bounds b, float tolerance)
        {
            return a.min.x < b.max.x - tolerance && a.max.x > b.min.x + tolerance &&
                   a.min.y < b.max.y - tolerance && a.max.y > b.min.y + tolerance &&
                   a.min.z < b.max.z - tolerance && a.max.z > b.min.z + tolerance;
        }
    }
}
