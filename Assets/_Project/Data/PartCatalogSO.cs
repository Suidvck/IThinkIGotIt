using System.Collections.Generic;
using UnityEngine;

namespace ITGI.Data
{
    [CreateAssetMenu(fileName = "PartCatalog", menuName = "ITGI/Data/Part Catalog", order = 2)]
    public class PartCatalogSO : ScriptableObject
    {
        [SerializeField] private List<PartDataSO> parts = new List<PartDataSO>();

        private Dictionary<string, PartDataSO> lookup;

        public IReadOnlyList<PartDataSO> Parts => parts;
        public int Count => parts != null ? parts.Count : 0;

        public PartDataSO GetById(string partId)
        {
            if (string.IsNullOrWhiteSpace(partId))
            {
                return null;
            }

            EnsureLookup();
            return lookup.TryGetValue(partId, out PartDataSO part) ? part : null;
        }

        public PartDataSO GetAt(int index)
        {
            if (parts == null || index < 0 || index >= parts.Count)
            {
                return null;
            }

            return parts[index];
        }

        public List<PartDataSO> GetByCategory(PartCategory category)
        {
            List<PartDataSO> result = new List<PartDataSO>();
            if (parts == null)
            {
                return result;
            }

            for (int i = 0; i < parts.Count; i++)
            {
                PartDataSO part = parts[i];
                if (part != null && part.Category == category)
                {
                    result.Add(part);
                }
            }

            return result;
        }

        public void SetParts(IEnumerable<PartDataSO> newParts)
        {
            parts = new List<PartDataSO>();
            if (newParts != null)
            {
                foreach (PartDataSO part in newParts)
                {
                    if (part != null)
                    {
                        parts.Add(part);
                    }
                }
            }

            RebuildLookup();
        }

        private void OnEnable()
        {
            RebuildLookup();
        }

        private void OnValidate()
        {
            RebuildLookup();
        }

        private void EnsureLookup()
        {
            if (lookup == null)
            {
                RebuildLookup();
            }
        }

        private void RebuildLookup()
        {
            lookup = new Dictionary<string, PartDataSO>();
            if (parts == null)
            {
                return;
            }

            for (int i = 0; i < parts.Count; i++)
            {
                PartDataSO part = parts[i];
                if (part != null && !string.IsNullOrWhiteSpace(part.PartId))
                {
                    lookup[part.PartId] = part;
                }
            }
        }
    }
}
