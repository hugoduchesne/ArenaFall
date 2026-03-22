[System.Serializable]
public class ControlProfile
{
    public string deviceId; // "keyboard_mouse" ou "gamepad"
    public string devicePath;
    public string bindingOverridesJson;
    public AxisSettings moveAxisSettings;
}
