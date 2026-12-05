namespace ITGI.Core.Interfaces
{
    /// <summary>
    /// Implemented by active contraption parts (motors, wheels, pistons, winches, hinges, horn/lights)
    /// driven by control signals from seats or switches.
    /// </summary>
    public interface IActuator
    {
        string ActuatorId { get; }
        void Activate(float value);
    }

    /// <summary>
    /// Extended actuator contract for parts that support multiple named input bindings
    /// (e.g., WheelActuator handling Throttle, Steer, and Brake; HornLightActuator handling Horn and Lights).
    /// </summary>
    public interface IChannelActuator : IActuator
    {
        void ActivateChannel(string bindingName, float value);
        void ResetActuator();
    }
}
