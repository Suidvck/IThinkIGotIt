using System;
using System.Collections.Generic;
using UnityEngine;

namespace ITGI.Data
{
    [CreateAssetMenu(fileName = "TraitCatalog", menuName = "ITGI/Data/Trait Catalog", order = 4)]
    public class TraitCatalogSO : ScriptableObject
    {
        [SerializeField] private List<HiddenTraitSO> traits = new List<HiddenTraitSO>();

        private Dictionary<string, HiddenTraitSO> lookupById;
        private Dictionary<HiddenTraitType, HiddenTraitSO> lookupByType;

        public IReadOnlyList<HiddenTraitSO> Traits => traits;
        public int Count => traits != null ? traits.Count : 0;

        public HiddenTraitSO GetById(string traitId)
        {
            if (string.IsNullOrWhiteSpace(traitId))
            {
                return null;
            }

            EnsureLookups();
            return lookupById.TryGetValue(traitId, out HiddenTraitSO trait) ? trait : null;
        }

        public HiddenTraitSO GetByType(HiddenTraitType type)
        {
            if (type == HiddenTraitType.None)
            {
                return null;
            }

            EnsureLookups();
            return lookupByType.TryGetValue(type, out HiddenTraitSO trait) ? trait : null;
        }

        public HiddenTraitSO RollRandomTraitForCategory(PartCategory category, System.Random rng = null)
        {
            if (traits == null || traits.Count == 0)
            {
                return null;
            }

            List<HiddenTraitSO> candidates = new List<HiddenTraitSO>();
            float totalWeight = 0f;

            for (int i = 0; i < traits.Count; i++)
            {
                HiddenTraitSO t = traits[i];
                if (t != null && t.IsPreferredForCategory(category))
                {
                    candidates.Add(t);
                    totalWeight += t.SelectionWeight;
                }
            }

            if (candidates.Count == 0)
            {
                for (int i = 0; i < traits.Count; i++)
                {
                    HiddenTraitSO t = traits[i];
                    if (t != null)
                    {
                        candidates.Add(t);
                        totalWeight += t.SelectionWeight;
                    }
                }
            }

            if (candidates.Count == 0)
            {
                return null;
            }

            float roll = (float)(rng != null ? rng.NextDouble() : UnityEngine.Random.value) * totalWeight;
            float cumulative = 0f;
            for (int i = 0; i < candidates.Count; i++)
            {
                cumulative += candidates[i].SelectionWeight;
                if (roll <= cumulative)
                {
                    return candidates[i];
                }
            }

            return candidates[candidates.Count - 1];
        }

        public void SetTraits(IEnumerable<HiddenTraitSO> newTraits)
        {
            traits = new List<HiddenTraitSO>();
            if (newTraits != null)
            {
                foreach (HiddenTraitSO t in newTraits)
                {
                    if (t != null)
                    {
                        traits.Add(t);
                    }
                }
            }

            RebuildLookups();
        }

        private void OnEnable() => RebuildLookups();
        private void OnValidate() => RebuildLookups();

        private void EnsureLookups()
        {
            if (lookupById == null || lookupByType == null)
            {
                RebuildLookups();
            }
        }

        private void RebuildLookups()
        {
            lookupById = new Dictionary<string, HiddenTraitSO>();
            lookupByType = new Dictionary<HiddenTraitType, HiddenTraitSO>();
            if (traits == null)
            {
                return;
            }

            for (int i = 0; i < traits.Count; i++)
            {
                HiddenTraitSO t = traits[i];
                if (t == null)
                {
                    continue;
                }

                if (!string.IsNullOrWhiteSpace(t.TraitId))
                {
                    lookupById[t.TraitId] = t;
                }

                if (t.TraitType != HiddenTraitType.None)
                {
                    lookupByType[t.TraitType] = t;
                }
            }
        }
    }
}
