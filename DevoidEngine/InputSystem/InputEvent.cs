namespace DevoidEngine.InputSystem
{
    public struct InputEvent
    {
        public InputEventType EventType;

        public uint DeviceId;
        public InputDeviceType DeviceType; // NOT DeviceId
        public ushort Control;
        public float Value;
        public InputValueType ControlType;
        public ControlKind ControlKind;
        public char Character;
        public bool Consumed;
    }
}
