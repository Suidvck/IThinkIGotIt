using System.Collections.Generic;
using UnityEngine;

namespace ITGI.Data
{
    [CreateAssetMenu(fileName = "ContractCatalog", menuName = "ITGI/Data/Contract Catalog", order = 6)]
    public class ContractCatalogSO : ScriptableObject
    {
        [SerializeField] private List<ContractSO> contracts = new List<ContractSO>();

        private Dictionary<string, ContractSO> lookup;

        public IReadOnlyList<ContractSO> Contracts => contracts;
        public int Count => contracts != null ? contracts.Count : 0;

        public ContractSO GetById(string contractId)
        {
            if (string.IsNullOrWhiteSpace(contractId))
            {
                return null;
            }

            EnsureLookup();
            return lookup.TryGetValue(contractId, out ContractSO c) ? c : null;
        }

        public ContractSO GetAt(int index)
        {
            if (contracts == null || index < 0 || index >= contracts.Count)
            {
                return null;
            }
            return contracts[index];
        }

        public void SetContracts(IEnumerable<ContractSO> items)
        {
            contracts = new List<ContractSO>();
            if (items != null)
            {
                foreach (ContractSO c in items)
                {
                    if (c != null)
                    {
                        contracts.Add(c);
                    }
                }
            }
            RebuildLookup();
        }

        private void OnEnable() => RebuildLookup();
        private void OnValidate() => RebuildLookup();

        private void EnsureLookup()
        {
            if (lookup == null) RebuildLookup();
        }

        private void RebuildLookup()
        {
            lookup = new Dictionary<string, ContractSO>();
            if (contracts == null) return;
            for (int i = 0; i < contracts.Count; i++)
            {
                ContractSO c = contracts[i];
                if (c != null && !string.IsNullOrWhiteSpace(c.ContractId))
                {
                    lookup[c.ContractId] = c;
                }
            }
        }
    }
}
