namespace ITGI.Core.Interfaces
{
    /// <summary>
    /// Contract evaluation check interface for modular Goal / Specification / Situation checks (Milestone 5+).
    /// </summary>
    public interface IConditionCheck
    {
        string ConditionId { get; }
        bool Evaluate(out string summary);
    }
}
