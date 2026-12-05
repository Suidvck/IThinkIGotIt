namespace ITGI.Core.Interfaces
{
    /// <summary>
    /// Implemented by control-emitting contraption parts (Driver Seat, Control Switch)
    /// that route control inputs to wired IActuator targets during Simulate Mode.
    /// </summary>
    public interface IControlSource
    {
        string ControlSourceId { get; }
        int WireCount { get; }
        void ClearWires();
        void AddWire(IActuator target, string bindingName);
    }
}
