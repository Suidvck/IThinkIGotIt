using System;
using System.Collections.Generic;
using UnityEngine;

namespace ITGI.Core
{
    public static class JointTypeNames
    {
        public const string Fixed = "Fixed";
        public const string Hinge = "Hinge";
        public const string Spring = "Spring";
        public const string Piston = "Piston";
        public const string Wheel = "Wheel";
        public const string Rope = "Rope";
    }

    [Serializable]
    public class BlueprintData
    {
        public string blueprintId = "bp_001";
        public string name = "Untitled Contraption";
        public int version = 1;
        public List<BlueprintPartData> parts = new List<BlueprintPartData>();
        public List<BlueprintConnectionData> connections = new List<BlueprintConnectionData>();
        public List<BlueprintWireData> wires = new List<BlueprintWireData>();

        public BlueprintData Clone()
        {
            BlueprintData copy = new BlueprintData
            {
                blueprintId = blueprintId,
                name = name,
                version = version,
                parts = new List<BlueprintPartData>(parts != null ? parts.Count : 0),
                connections = new List<BlueprintConnectionData>(connections != null ? connections.Count : 0),
                wires = new List<BlueprintWireData>(wires != null ? wires.Count : 0)
            };

            if (parts != null)
            {
                for (int i = 0; i < parts.Count; i++)
                {
                    if (parts[i] != null)
                    {
                        copy.parts.Add(parts[i].Clone());
                    }
                }
            }

            if (connections != null)
            {
                for (int i = 0; i < connections.Count; i++)
                {
                    if (connections[i] != null)
                    {
                        copy.connections.Add(connections[i].Clone());
                    }
                }
            }

            if (wires != null)
            {
                for (int i = 0; i < wires.Count; i++)
                {
                    if (wires[i] != null)
                    {
                        copy.wires.Add(wires[i].Clone());
                    }
                }
            }

            return copy;
        }

        public static float[] FromVector3(Vector3 value)
        {
            return new[] { value.x, value.y, value.z };
        }

        public static Vector3 ToVector3(float[] values, Vector3 fallback = default)
        {
            if (values == null || values.Length < 3)
            {
                return fallback;
            }

            return new Vector3(values[0], values[1], values[2]);
        }

        public static float[] FromQuaternion(Quaternion value)
        {
            return new[] { value.x, value.y, value.z, value.w };
        }

        public static Quaternion ToQuaternion(float[] values)
        {
            if (values == null || values.Length < 4)
            {
                return Quaternion.identity;
            }

            Quaternion q = new Quaternion(values[0], values[1], values[2], values[3]);
            float sqrMag = q.x * q.x + q.y * q.y + q.z * q.z + q.w * q.w;
            return sqrMag > 0.00001f ? Quaternion.Normalize(q) : Quaternion.identity;
        }
    }

    [Serializable]
    public class BlueprintPartData
    {
        public string instanceId;
        public string partDataId;
        public float[] position = new float[3];
        public float[] rotation = new[] { 0f, 0f, 0f, 1f };
        public string hiddenTraitId;

        public Vector3 GetPosition() => BlueprintData.ToVector3(position);
        public void SetPosition(Vector3 value) => position = BlueprintData.FromVector3(value);

        public Quaternion GetRotation() => BlueprintData.ToQuaternion(rotation);
        public void SetRotation(Quaternion value) => rotation = BlueprintData.FromQuaternion(value);

        public BlueprintPartData Clone()
        {
            return new BlueprintPartData
            {
                instanceId = instanceId,
                partDataId = partDataId,
                position = position != null ? (float[])position.Clone() : new float[3],
                rotation = rotation != null ? (float[])rotation.Clone() : new[] { 0f, 0f, 0f, 1f },
                hiddenTraitId = hiddenTraitId
            };
        }
    }

    [Serializable]
    public class BlueprintConnectionData
    {
        public string connectionId;
        public string partAId;
        public string partBId;
        public string jointType = JointTypeNames.Fixed;
        public float[] anchorA = new float[3];
        public float[] anchorB = new float[3];
        public float[] axis = new[] { 0f, 1f, 0f };

        public Vector3 GetAnchorA() => BlueprintData.ToVector3(anchorA);
        public void SetAnchorA(Vector3 value) => anchorA = BlueprintData.FromVector3(value);

        public Vector3 GetAnchorB() => BlueprintData.ToVector3(anchorB);
        public void SetAnchorB(Vector3 value) => anchorB = BlueprintData.FromVector3(value);

        public Vector3 GetAxis() => BlueprintData.ToVector3(axis, Vector3.up);
        public void SetAxis(Vector3 value) => axis = BlueprintData.FromVector3(value.sqrMagnitude > 0.0001f ? value.normalized : Vector3.up);

        public BlueprintConnectionData Clone()
        {
            return new BlueprintConnectionData
            {
                connectionId = connectionId,
                partAId = partAId,
                partBId = partBId,
                jointType = jointType,
                anchorA = anchorA != null ? (float[])anchorA.Clone() : new float[3],
                anchorB = anchorB != null ? (float[])anchorB.Clone() : new float[3],
                axis = axis != null ? (float[])axis.Clone() : new[] { 0f, 1f, 0f }
            };
        }
    }

    [Serializable]
    public class BlueprintWireData
    {
        public string sourcePartId;
        public string targetPartId;
        public string bindingName;

        public BlueprintWireData Clone()
        {
            return new BlueprintWireData
            {
                sourcePartId = sourcePartId,
                targetPartId = targetPartId,
                bindingName = bindingName
            };
        }
    }
}
