using System.Collections.Generic;
using UnityEngine;

public class InputManager : MonoBehaviour
{
    public static InputManager Instance { get; private set; }

    private readonly Dictionary<string, ControlProfile> _profiles = new();

    private void Awake()
    {
        if (Instance != null) { Destroy(gameObject); return; }
        Instance = this;
        DontDestroyOnLoad(gameObject);

        _profiles["keyboard_mouse"] = Load("keyboard_mouse");
        _profiles["gamepad"]        = Load("gamepad");

        Debug.Log("InputManager chargé ✓");
    }

    public ControlProfile GetProfile(string deviceId)
    {
        return _profiles.TryGetValue(deviceId, out var p) ? p : null;
    }

    public void SaveProfile(ControlProfile profile)
    {
        _profiles[profile.deviceId] = profile;
        string key = "input_profile_" + profile.deviceId;
        PlayerPrefs.SetString(key, JsonUtility.ToJson(profile));
        PlayerPrefs.Save();
        Debug.Log($"Profil sauvegardé : {profile.deviceId}");
    }

    public void ResetProfile(string deviceId)
    {
        string key = "input_profile_" + deviceId;
        PlayerPrefs.DeleteKey(key);
        _profiles[deviceId] = new ControlProfile
        {
            deviceId = deviceId,
            moveAxisSettings = new AxisSettings { deadZone = 0.1f }
        };
        Debug.Log($"Profil réinitialisé : {deviceId}");
    }

    private ControlProfile Load(string deviceId)
    {
        string key = "input_profile_" + deviceId;
        if (!PlayerPrefs.HasKey(key))
            return new ControlProfile
            {
                deviceId = deviceId,
                moveAxisSettings = new AxisSettings { deadZone = 0.1f }
            };

        return JsonUtility.FromJson<ControlProfile>(PlayerPrefs.GetString(key));
    }
}
