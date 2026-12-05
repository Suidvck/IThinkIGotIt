using ITGI.Core;
using UnityEngine;

namespace ITGI.Gameplay
{
    /// <summary>
    /// Generates clean, balanced, pre-welded and pre-wired vehicle blueprints
    /// so players in Vehicle Sandbox mode can spawn and test-drive immediately.
    /// </summary>
    public static class VehiclePresetFactory
    {
        public static BlueprintData CreateStarterCarBlueprint()
        {
            BlueprintData bp = new BlueprintData
            {
                blueprintId = "preset_starter_car",
                name = "Starter Off-Road Buggy",
                version = 1
            };

            // Core Frame: Metal Plate deck + Left/Right Steel Beam side rails + Orange Front Bumper
            // Rails hug the deck edge (x = ±0.90) so nothing interpenetrates the 1.52 m wide plate.
            AddPart(bp, "starter_chassis", "metal_plate", new Vector3(0f, 0.86f, 0f), Quaternion.identity);
            AddPart(bp, "starter_rail_l", "steel_beam", new Vector3(-0.90f, 0.86f, 0f), Quaternion.identity);
            AddPart(bp, "starter_rail_r", "steel_beam", new Vector3(0.90f, 0.86f, 0f), Quaternion.identity);
            AddPart(bp, "starter_bumper", "rubber_bumper", new Vector3(0f, 0.86f, 1.10f), Quaternion.identity);

            // Cockpit (seat base flush on the deck), rear drive unit, front headlight/horn pod.
            // Upright SM_DriverSeat spans local y [-0.22..+0.79], z [-0.45..+0.45]:
            // seat y=0.94..1.95 (flush on deck max.y=0.935), z=-0.11..+0.79 (clear of motor -0.16 & horn +0.84).
            AddPart(bp, "starter_seat", "driver_seat", new Vector3(0f, 1.16f, 0.34f), Quaternion.identity);
            AddPart(bp, "starter_motor", "electric_motor", new Vector3(0f, 1.19f, -0.62f), Quaternion.identity);
            AddPart(bp, "starter_horn", "headlight_horn", new Vector3(0f, 1.22f, 1.05f), Quaternion.identity);

            // 4 Large Off-Road Wheels (clear 4 cm gap to the side rails, wide stable track)
            AddPart(bp, "starter_fl", "large_wheel", new Vector3(-1.33f, 0.72f, 0.85f), Quaternion.identity);
            AddPart(bp, "starter_fr", "large_wheel", new Vector3(1.33f, 0.72f, 0.85f), Quaternion.identity);
            AddPart(bp, "starter_rl", "large_wheel", new Vector3(-1.33f, 0.72f, -0.85f), Quaternion.identity);
            AddPart(bp, "starter_rr", "large_wheel", new Vector3(1.33f, 0.72f, -0.85f), Quaternion.identity);

            // Rigid Welds (double-braced wheels for jump landings)
            AddConnection(bp, "sc_rail_l", "starter_rail_l", "starter_chassis");
            AddConnection(bp, "sc_rail_r", "starter_rail_r", "starter_chassis");
            AddConnection(bp, "sc_bumper", "starter_bumper", "starter_chassis");
            AddConnection(bp, "sc_seat", "starter_seat", "starter_chassis");
            AddConnection(bp, "sc_motor", "starter_motor", "starter_chassis");
            AddConnection(bp, "sc_horn", "starter_horn", "starter_motor");

            AddConnection(bp, "sc_fl_rail", "starter_fl", "starter_rail_l");
            AddConnection(bp, "sc_fr_rail", "starter_fr", "starter_rail_r");
            AddConnection(bp, "sc_rl_rail", "starter_rl", "starter_rail_l");
            AddConnection(bp, "sc_rr_rail", "starter_rr", "starter_rail_r");
            AddConnection(bp, "sc_fl_deck", "starter_fl", "starter_chassis");
            AddConnection(bp, "sc_fr_deck", "starter_fr", "starter_chassis");
            AddConnection(bp, "sc_rl_deck", "starter_rl", "starter_chassis");
            AddConnection(bp, "sc_rr_deck", "starter_rr", "starter_chassis");

            // Pre-Wired Controls from Driver Seat -> 4WD Wheels, Front Steering, Brakes, Motor, Lights & Horn
            AddWire(bp, "starter_seat", "starter_fl", InputBindings.Throttle);
            AddWire(bp, "starter_seat", "starter_fr", InputBindings.Throttle);
            AddWire(bp, "starter_seat", "starter_rl", InputBindings.Throttle);
            AddWire(bp, "starter_seat", "starter_rr", InputBindings.Throttle);
            AddWire(bp, "starter_seat", "starter_fl", InputBindings.Steer);
            AddWire(bp, "starter_seat", "starter_fr", InputBindings.Steer);
            AddWire(bp, "starter_seat", "starter_fl", InputBindings.Brake);
            AddWire(bp, "starter_seat", "starter_fr", InputBindings.Brake);
            AddWire(bp, "starter_seat", "starter_rl", InputBindings.Brake);
            AddWire(bp, "starter_seat", "starter_rr", InputBindings.Brake);
            AddWire(bp, "starter_seat", "starter_motor", InputBindings.Throttle);
            AddWire(bp, "starter_seat", "starter_horn", InputBindings.Horn);
            AddWire(bp, "starter_seat", "starter_horn", InputBindings.Lights);

            return bp;
        }

        private static void AddPart(BlueprintData bp, string instanceId, string partDataId, Vector3 pos, Quaternion rot)
        {
            BlueprintPartData p = new BlueprintPartData
            {
                instanceId = instanceId,
                partDataId = partDataId
            };
            p.SetPosition(pos);
            p.SetRotation(rot);
            bp.parts.Add(p);
        }

        private static void AddConnection(BlueprintData bp, string connId, string partA, string partB)
        {
            BlueprintConnectionData c = new BlueprintConnectionData
            {
                connectionId = connId,
                partAId = partA,
                partBId = partB,
                jointType = JointTypeNames.Fixed
            };
            c.SetAxis(Vector3.up);
            bp.connections.Add(c);
        }

        private static void AddWire(BlueprintData bp, string sourceId, string targetId, string binding)
        {
            bp.wires.Add(new BlueprintWireData
            {
                sourcePartId = sourceId,
                targetPartId = targetId,
                bindingName = binding
            });
        }
    }
}
