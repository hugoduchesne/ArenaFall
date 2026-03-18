[System.Serializable]
public class ControlProfile
{
    public string playerId;              // "host" ou "client"
    public string devicePath;            // Ex: "<Keyboard>" ou "<Gamepad>"
    public string bindingOverridesJson;  // Retour de SaveBindingOverridesAsJson()
    public AxisSettings moveAxisSettings;
}
