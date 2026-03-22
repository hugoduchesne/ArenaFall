using UnityEngine;

public class InputProfileSaver : MonoBehaviour
{
    // Clé PlayerPrefs : "input_profile_" + playerId
    // Ex: "input_profile_host" ou "input_profile_client"

    public void Save(ControlProfile profile)
    {
        string key = "input_profile_" + profile.deviceId;
        PlayerPrefs.SetString(key, JsonUtility.ToJson(profile));
        PlayerPrefs.Save();
    }

    public ControlProfile Load(string deviceId)
    {
        string key = "input_profile_" + deviceId;
        if (!PlayerPrefs.HasKey(key))
            return new ControlProfile { deviceId = deviceId, moveAxisSettings = new AxisSettings { deadZone = 0.1f } };
        return JsonUtility.FromJson<ControlProfile>(PlayerPrefs.GetString(key));
    }

    public void Delete(string deviceId)
    {
        PlayerPrefs.DeleteKey("input_profile_" + deviceId);
    }
}
