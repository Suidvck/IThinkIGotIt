using ITGI.Core;
using ITGI.Simulation.Actuators;
using UnityEngine;

namespace ITGI.Simulation
{
    /// <summary>
    /// Creates configured Unity physics joints from BlueprintConnectionData with break forces,
    /// solver preprocessing configuration, actuator binding, and automatic 1:10 mass ratio clamping.
    /// </summary>
    public static class JointFactory
    {
        public const float FallbackBreakForce = 15000f;
        public const float FallbackBreakTorque = 12000f;

        public static Joint CreateJoint(
            ContraptionPart partA,
            ContraptionPart partB,
            BlueprintConnectionData connection,
            bool disablePreprocessingForHighForce = true)
        {
            if (partA == null || partB == null || partA == partB || connection == null)
            {
                return null;
            }

            Rigidbody bodyA = partA.Rigidbody;
            Rigidbody bodyB = partB.Rigidbody;
            if (bodyA == null || bodyB == null)
            {
                return null;
            }

            string jointType = string.IsNullOrWhiteSpace(connection.jointType)
                ? JointTypeNames.Fixed
                : connection.jointType;

            Joint joint;
            switch (jointType)
            {
                case JointTypeNames.Hinge:
                    joint = CreateHingeJoint(partA, partB, connection);
                    break;

                case JointTypeNames.Spring:
                case JointTypeNames.Piston:
                case JointTypeNames.Rope:
                    joint = CreateConfigurableJoint(partA, partB, connection, jointType);
                    break;

                case JointTypeNames.Fixed:
                default:
                    joint = partA.gameObject.AddComponent<FixedJoint>();
                    break;
            }

            ConfigureCommonJointSettings(joint, partA, partB, connection, disablePreprocessingForHighForce);
            partA.RegisterHostedJoint(joint, connection.connectionId, partB.InstanceId);
            BindActuatorToJoint(partA, partB, joint, jointType);
            return joint;
        }

        private static HingeJoint CreateHingeJoint(
            ContraptionPart partA,
            ContraptionPart partB,
            BlueprintConnectionData connection)
        {
            HingeJoint hinge = partA.gameObject.AddComponent<HingeJoint>();
            hinge.axis = connection.GetAxis();
            return hinge;
        }

        private static ConfigurableJoint CreateConfigurableJoint(
            ContraptionPart partA,
            ContraptionPart partB,
            BlueprintConnectionData connection,
            string jointType)
        {
            ConfigurableJoint cfg = partA.gameObject.AddComponent<ConfigurableJoint>();
            cfg.axis = connection.GetAxis();

            if (jointType == JointTypeNames.Spring)
            {
                cfg.xMotion = ConfigurableJointMotion.Locked;
                cfg.yMotion = ConfigurableJointMotion.Limited;
                cfg.zMotion = ConfigurableJointMotion.Locked;
                cfg.angularXMotion = ConfigurableJointMotion.Locked;
                cfg.angularYMotion = ConfigurableJointMotion.Locked;
                cfg.angularZMotion = ConfigurableJointMotion.Locked;

                SoftJointLimit limit = cfg.linearLimit;
                limit.limit = 0.55f;
                cfg.linearLimit = limit;

                cfg.yDrive = new JointDrive
                {
                    positionSpring = 2200f,
                    positionDamper = 140f,
                    maximumForce = 12000f
                };
            }
            else if (jointType == JointTypeNames.Piston)
            {
                cfg.xMotion = ConfigurableJointMotion.Locked;
                cfg.yMotion = ConfigurableJointMotion.Limited;
                cfg.zMotion = ConfigurableJointMotion.Locked;
                cfg.angularXMotion = ConfigurableJointMotion.Locked;
                cfg.angularYMotion = ConfigurableJointMotion.Locked;
                cfg.angularZMotion = ConfigurableJointMotion.Locked;

                SoftJointLimit limit = cfg.linearLimit;
                limit.limit = 1.2f;
                cfg.linearLimit = limit;

                cfg.yDrive = new JointDrive
                {
                    positionSpring = 4000f,
                    positionDamper = 250f,
                    maximumForce = 8000f
                };
            }
            else if (jointType == JointTypeNames.Rope)
            {
                cfg.xMotion = ConfigurableJointMotion.Limited;
                cfg.yMotion = ConfigurableJointMotion.Limited;
                cfg.zMotion = ConfigurableJointMotion.Limited;
                cfg.angularXMotion = ConfigurableJointMotion.Free;
                cfg.angularYMotion = ConfigurableJointMotion.Free;
                cfg.angularZMotion = ConfigurableJointMotion.Free;

                SoftJointLimit limit = cfg.linearLimit;
                limit.limit = Mathf.Max(0.5f, Vector3.Distance(partA.transform.position, partB.transform.position));
                cfg.linearLimit = limit;
            }

            return cfg;
        }

        private static void BindActuatorToJoint(
            ContraptionPart partA,
            ContraptionPart partB,
            Joint joint,
            string jointType)
        {
            if (joint is HingeJoint hinge)
            {
                HingeActuator ha = partA.GetComponent<HingeActuator>() ?? partB.GetComponent<HingeActuator>();
                if (ha != null)
                {
                    ha.BindJoint(hinge);
                }
            }
            else if (joint is ConfigurableJoint cfg)
            {
                if (jointType == JointTypeNames.Piston)
                {
                    PistonActuator pa = partA.GetComponent<PistonActuator>() ?? partB.GetComponent<PistonActuator>();
                    if (pa != null)
                    {
                        pa.BindJoint(cfg);
                    }
                }
                else if (jointType == JointTypeNames.Rope)
                {
                    WinchActuator waA = partA.GetComponent<WinchActuator>();
                    if (waA != null)
                    {
                        waA.BindJoint(cfg, partB.transform);
                    }
                    else
                    {
                        WinchActuator waB = partB.GetComponent<WinchActuator>();
                        if (waB != null)
                        {
                            waB.BindJoint(cfg, partA.transform);
                        }
                    }
                }
            }
        }

        private static void ConfigureCommonJointSettings(
            Joint joint,
            ContraptionPart partA,
            ContraptionPart partB,
            BlueprintConnectionData connection,
            bool disablePreprocessingForHighForce)
        {
            joint.connectedBody = partB.Rigidbody;

            Vector3 anchorA = connection.GetAnchorA();
            Vector3 anchorB = connection.GetAnchorB();
            bool hasExplicitAnchors = anchorA.sqrMagnitude > 0.000001f || anchorB.sqrMagnitude > 0.000001f;

            if (hasExplicitAnchors)
            {
                joint.autoConfigureConnectedAnchor = false;
                joint.anchor = anchorA;
                joint.connectedAnchor = anchorB;
            }
            else
            {
                joint.autoConfigureConnectedAnchor = true;
                joint.anchor = Vector3.zero;
            }

            float breakForceA = partA.PartData != null ? partA.PartData.DefaultBreakForce : FallbackBreakForce;
            float breakForceB = partB.PartData != null ? partB.PartData.DefaultBreakForce : FallbackBreakForce;
            float breakTorqueA = partA.PartData != null ? partA.PartData.DefaultBreakTorque : FallbackBreakTorque;
            float breakTorqueB = partB.PartData != null ? partB.PartData.DefaultBreakTorque : FallbackBreakTorque;

            if (partA.ResolvedTrait != null)
            {
                breakForceA *= partA.ResolvedTrait.BreakForceMultiplier;
                breakTorqueA *= partA.ResolvedTrait.BreakTorqueMultiplier;
            }

            if (partB.ResolvedTrait != null)
            {
                breakForceB *= partB.ResolvedTrait.BreakForceMultiplier;
                breakTorqueB *= partB.ResolvedTrait.BreakTorqueMultiplier;
            }

            joint.breakForce = Mathf.Max(50f, Mathf.Min(breakForceA, breakForceB));
            joint.breakTorque = Mathf.Max(50f, Mathf.Min(breakTorqueA, breakTorqueB));
            joint.enableCollision = false;
            joint.enablePreprocessing = !disablePreprocessingForHighForce;

            PhysicsStabilityHelper.ApplyMassRatioClamping(
                joint,
                partA.Rigidbody,
                partB.Rigidbody,
                PhysicsStabilityHelper.MaxMassRatio);
        }
    }
}
