namespace ITGI.Core.Interfaces
{
    /// <summary>
    /// Decoupled inventory contract consumed by BuildManager (ITGI.BuildSystem) and implemented by
    /// InventoryManager (ITGI.Gameplay) so BuildSystem has no circular dependency on Gameplay.
    /// </summary>
    public interface IPartInventoryProvider
    {
        bool UseInventoryEnforcement { get; }
        bool HasAvailablePart(string partDataId);
        int GetAvailableCount(string partDataId);
        bool TryReserveForPlacement(string partDataId, out string reservedInstanceId, out string hiddenTraitId);
        void MarkInstancePlaced(string instanceId, string partDataId, string hiddenTraitId);
        void ReturnToInventory(string instanceId, string partDataId, string hiddenTraitId);
        void ReleaseAllPlacedParts();
    }
}
