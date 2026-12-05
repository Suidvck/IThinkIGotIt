namespace ITGI.Core
{
    public enum CameraViewMode
    {
        FirstPerson = 0,
        ThirdPerson = 1
    }

    public static class InputBindings
    {
        public const string Throttle = "Throttle";
        public const string Steer = "Steer";
        public const string Brake = "Brake";
        public const string Action1 = "Action1";
        public const string Action2 = "Action2";
        public const string Winch = "Winch";
        public const string Horn = "Horn";
        public const string Lights = "Lights";
        public const string Toggle = "Toggle";

        public static readonly string[] All =
        {
            Throttle,
            Steer,
            Brake,
            Action1,
            Action2,
            Winch,
            Horn,
            Lights,
            Toggle
        };
    }
}
