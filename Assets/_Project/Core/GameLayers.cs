using UnityEngine;

namespace ITGI.Core
{
    public static class GameLayers
    {
        public const string BuildPreviewName = "BuildPreview";
        public const string ContraptionName = "Contraption";
        public const string WorkshopFloorName = "WorkshopFloor";
        public const string PlayerName = "Player";
        public const string GhostPreviewName = "GhostPreview";

        public static int BuildPreview => GetLayerOrDefault(BuildPreviewName, 8);
        public static int Contraption => GetLayerOrDefault(ContraptionName, 9);
        public static int WorkshopFloor => GetLayerOrDefault(WorkshopFloorName, 10);
        public static int Player => GetLayerOrDefault(PlayerName, 11);
        public static int GhostPreview => GetLayerOrDefault(GhostPreviewName, 12);

        public static int GetLayerOrDefault(string layerName, int fallbackLayer)
        {
            int layer = LayerMask.NameToLayer(layerName);
            return layer >= 0 ? layer : fallbackLayer;
        }

        public static int GetLayerMask(params string[] layerNames)
        {
            int mask = 0;
            for (int i = 0; i < layerNames.Length; i++)
            {
                int layer = LayerMask.NameToLayer(layerNames[i]);
                if (layer >= 0)
                {
                    mask |= 1 << layer;
                }
            }
            return mask;
        }

        public static void SetLayerRecursively(GameObject target, int layer)
        {
            if (target == null)
            {
                return;
            }

            Transform root = target.transform;
            root.gameObject.layer = layer;
            int childCount = root.childCount;
            for (int i = 0; i < childCount; i++)
            {
                SetLayerRecursively(root.GetChild(i).gameObject, layer);
            }
        }
    }
}
