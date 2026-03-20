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

        _profiles["player1"] = Load("player1");
        _profiles["player2"] = Load("player2");

        Debug.Log("InputManager chargé ✓");
    }

    public ControlProfile GetProfile(string playerId)
    {
        return _profiles.TryGetValue(playerId, out var p) ? p : null;
    }

    public void SaveProfile(ControlProfile profile)
    {
        _profiles[profile.playerId] = profile;
        string key = "input_profile_" + profile.playerId;
        PlayerPrefs.SetString(key, JsonUtility.ToJson(profile));
        PlayerPrefs.Save();
        Debug.Log($"Profil sauvegardé : {profile.playerId}");
    }

    public void ResetProfile(string playerId)
    {
        string key = "input_profile_" + playerId;
        PlayerPrefs.DeleteKey(key);
        _profiles[playerId] = new ControlProfile
        {
            playerId = playerId,
            moveAxisSettings = new AxisSettings { sensitivity = 1f, deadZone = 0.1f }
        };
        Debug.Log($"Profil réinitialisé : {playerId}");
    }

    private ControlProfile Load(string playerId)
    {
        string key = "input_profile_" + playerId;
        if (!PlayerPrefs.HasKey(key))
            return new ControlProfile
            {
                playerId = playerId,
                moveAxisSettings = new AxisSettings { sensitivity = 1f, deadZone = 0.1f }
            };

        return JsonUtility.FromJson<ControlProfile>(PlayerPrefs.GetString(key));
    }
}
