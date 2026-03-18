using UnityEngine;

public class InputProfileSaver : MonoBehaviour
{
    // Clé PlayerPrefs : "input_profile_" + playerId
    // Ex: "input_profile_host" ou "input_profile_client"

    public void Save(ControlProfile profile)
    {
        string key = "input_profile_" + profile.playerId;
        PlayerPrefs.SetString(key, JsonUtility.ToJson(profile));
        PlayerPrefs.Save();
    }

    public ControlProfile Load(string playerId)
    {
        string key = "input_profile_" + playerId;
        if (!PlayerPrefs.HasKey(key))
            return new ControlProfile { playerId = playerId, moveAxisSettings = new AxisSettings { sensitivity = 1f } };
        return JsonUtility.FromJson<ControlProfile>(PlayerPrefs.GetString(key));
    }

    public void Delete(string playerId)
    {
        PlayerPrefs.DeleteKey("input_profile_" + playerId);
    }
}
