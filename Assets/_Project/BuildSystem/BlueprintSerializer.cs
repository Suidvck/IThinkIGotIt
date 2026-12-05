using System;
using System.Collections.Generic;
using System.IO;
using ITGI.Core;
using UnityEngine;

namespace ITGI.BuildSystem
{
    /// <summary>
    /// Serializes and deserializes BlueprintData to/from JSON conforming to the MVP Blueprint Schema.
    /// </summary>
    public static class BlueprintSerializer
    {
        public const string BlueprintsFolder = "Blueprints";
        public const int CurrentSchemaVersion = 1;

        public static string ToJson(BlueprintData blueprint, bool prettyPrint = true)
        {
            if (blueprint == null)
            {
                throw new ArgumentNullException(nameof(blueprint));
            }

            NormalizeForSerialization(blueprint);
            return JsonUtility.ToJson(blueprint, prettyPrint);
        }

        public static BlueprintData FromJson(string json)
        {
            if (string.IsNullOrWhiteSpace(json))
            {
                return null;
            }

            BlueprintData data = JsonUtility.FromJson<BlueprintData>(json);
            if (data != null)
            {
                NormalizeAfterDeserialization(data);
            }
            return data;
        }

        public static bool Validate(BlueprintData blueprint, out string error)
        {
            if (blueprint == null)
            {
                error = "Blueprint is null.";
                return false;
            }

            if (blueprint.version <= 0)
            {
                error = "Blueprint version must be >= 1.";
                return false;
            }

            HashSet<string> partIds = new HashSet<string>();
            if (blueprint.parts != null)
            {
                for (int i = 0; i < blueprint.parts.Count; i++)
                {
                    BlueprintPartData part = blueprint.parts[i];
                    if (part == null || string.IsNullOrWhiteSpace(part.instanceId) || string.IsNullOrWhiteSpace(part.partDataId))
                    {
                        error = $"Invalid part entry at index {i}.";
                        return false;
                    }

                    if (!partIds.Add(part.instanceId))
                    {
                        error = $"Duplicate part instanceId '{part.instanceId}'.";
                        return false;
                    }
                }
            }

            if (blueprint.connections != null)
            {
                for (int i = 0; i < blueprint.connections.Count; i++)
                {
                    BlueprintConnectionData conn = blueprint.connections[i];
                    if (conn == null ||
                        !partIds.Contains(conn.partAId) ||
                        !partIds.Contains(conn.partBId) ||
                        conn.partAId == conn.partBId)
                    {
                        error = $"Invalid connection at index {i}.";
                        return false;
                    }
                }
            }

            if (blueprint.wires != null)
            {
                for (int i = 0; i < blueprint.wires.Count; i++)
                {
                    BlueprintWireData wire = blueprint.wires[i];
                    if (wire == null ||
                        !partIds.Contains(wire.sourcePartId) ||
                        !partIds.Contains(wire.targetPartId) ||
                        wire.sourcePartId == wire.targetPartId ||
                        string.IsNullOrWhiteSpace(wire.bindingName))
                    {
                        error = $"Invalid wire at index {i}.";
                        return false;
                    }
                }
            }

            error = null;
            return true;
        }

        public static string SaveToFile(
            BlueprintData blueprint,
            string fileName = null,
            string baseDirectoryOverride = null)
        {
            if (blueprint == null)
            {
                throw new ArgumentNullException(nameof(blueprint));
            }

            string rawName = string.IsNullOrWhiteSpace(fileName) ? blueprint.name : fileName;
            string safeName = SaveSystem.SanitizeFileName(rawName, "quicksave");
            if (!safeName.EndsWith(".json", StringComparison.OrdinalIgnoreCase))
            {
                safeName += ".json";
            }

            string relativePath = Path.Combine(BlueprintsFolder, safeName);
            string json = ToJson(blueprint, true);
            string savedPath = SaveSystem.SaveRawJson(relativePath, json, baseDirectoryOverride);
            EventBus.Publish(new BlueprintSavedEvent(blueprint.name, savedPath));
            return savedPath;
        }

        public static bool TryLoadFromFile(
            string fileName,
            out BlueprintData blueprint,
            string baseDirectoryOverride = null)
        {
            blueprint = null;
            if (string.IsNullOrWhiteSpace(fileName))
            {
                return false;
            }

            string safeName = SaveSystem.SanitizeFileName(fileName, "quicksave");
            if (!safeName.EndsWith(".json", StringComparison.OrdinalIgnoreCase))
            {
                safeName += ".json";
            }

            string relativePath = Path.Combine(BlueprintsFolder, safeName);
            if (!SaveSystem.TryLoadRawJson(relativePath, out string json, baseDirectoryOverride))
            {
                return false;
            }

            try
            {
                blueprint = FromJson(json);
                return blueprint != null;
            }
            catch (Exception ex)
            {
                Debug.LogError($"[BlueprintSerializer] Failed to parse blueprint '{fileName}': {ex.Message}");
                blueprint = null;
                return false;
            }
        }

        public static string[] ListSavedBlueprintNames(string baseDirectoryOverride = null)
        {
            string[] fullPaths = SaveSystem.ListFiles(BlueprintsFolder, "*.json", baseDirectoryOverride);
            string[] names = new string[fullPaths.Length];
            for (int i = 0; i < fullPaths.Length; i++)
            {
                names[i] = Path.GetFileNameWithoutExtension(fullPaths[i]);
            }
            return names;
        }

        private static void NormalizeForSerialization(BlueprintData blueprint)
        {
            if (blueprint.version <= 0)
            {
                blueprint.version = CurrentSchemaVersion;
            }

            if (string.IsNullOrWhiteSpace(blueprint.blueprintId))
            {
                blueprint.blueprintId = "bp_" + Guid.NewGuid().ToString("N").Substring(0, 8);
            }

            if (string.IsNullOrWhiteSpace(blueprint.name))
            {
                blueprint.name = "Workshop Blueprint";
            }

            blueprint.parts ??= new List<BlueprintPartData>();
            blueprint.connections ??= new List<BlueprintConnectionData>();
            blueprint.wires ??= new List<BlueprintWireData>();
        }

        private static void NormalizeAfterDeserialization(BlueprintData blueprint)
        {
            blueprint.parts ??= new List<BlueprintPartData>();
            blueprint.connections ??= new List<BlueprintConnectionData>();
            blueprint.wires ??= new List<BlueprintWireData>();

            for (int i = 0; i < blueprint.parts.Count; i++)
            {
                BlueprintPartData part = blueprint.parts[i];
                if (part != null && string.IsNullOrEmpty(part.hiddenTraitId))
                {
                    part.hiddenTraitId = null;
                }
            }
        }
    }
}
