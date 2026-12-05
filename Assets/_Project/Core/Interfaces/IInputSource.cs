namespace ITGI.Core.Interfaces
{
    /// <summary>
    /// Decoupled input contract between player/network input and contraption seat/control systems (Co-op ready).
    /// </summary>
    public interface IInputSource
    {
        float GetAxis(string bindingName);
        bool GetButton(string bindingName);
    }
}
