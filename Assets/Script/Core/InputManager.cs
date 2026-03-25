using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

public class InputManager : MonoBehaviour
{
    public static InputManager Instance { get; private set; }

    public event System.Action<ControlProfile> OnProfileSaved;

    [SerializeField] private InputActionAsset inputActionAsset;

    private readonly Dictionary<string, ControlProfile> _profiles = new();
    private readonly Dictionary<string, RebindController> _rebindControllers = new();
    private RebindController _rebindController;

    private void Awake()
    {
        if (Instance != null) { Destroy(gameObject); return; }
        Instance = this;
        DontDestroyOnLoad(gameObject);

        _profiles["keyboard_mouse"] = Load("keyboard_mouse");
        _profiles["gamepad"]        = Load("gamepad");

        Debug.Log("InputManager chargé ✓");
    }

    // ─── PROFILES ─────────────────────────────────────────────────────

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
        OnProfileSaved?.Invoke(profile);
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

        if (_rebindControllers.TryGetValue(deviceId, out var rc) && rc != null)
        {
            Destroy(rc.gameObject);
            _rebindControllers.Remove(deviceId); // ← important, forcer recréation
        }

        Debug.Log($"Profile reset: {deviceId}");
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

    // ─── REBIND ───────────────────────────────────────────────────────

    private void InitRebindController(string deviceId)
    {
        if (_rebindController != null)
            Destroy(_rebindController.gameObject);

        var go = new GameObject("RebindController");
        go.transform.SetParent(transform);
        _rebindController = go.AddComponent<RebindController>();
        _rebindController.Initialize(
            inputActionAsset,
            _profiles[deviceId].bindingOverridesJson
        );
    }

    public string GetBindingDisplayString(string deviceId, EAction action, int bindingIndex)
    {
        EnsureRebindController(deviceId);
        string group = deviceId == "gamepad" ? "Gamepad" : "Keyboard&Mouse";
        return _rebindControllers[deviceId].GetBindingDisplayString(action, bindingIndex, group);
    }

    public void StartRebind(string deviceId, EAction action, int bindingIndex,
        Action onComplete, Action onCancel = null)
    {
        EnsureRebindController(deviceId);
        string group = deviceId == "gamepad" ? "Gamepad" : "Keyboard&Mouse";

        _rebindControllers[deviceId].StartRebind(action, bindingIndex,
            onComplete: () =>
            {
                var profile = GetProfile(deviceId);
                profile.bindingOverridesJson = _rebindControllers[deviceId].SaveOverrides();
                SaveProfile(profile);
                onComplete?.Invoke();
            },
            onCancel: () => onCancel?.Invoke(),
            group: group);
    }

    private bool IsGamepadActive()
    {
        var controllers = FindObjectsByType<PlayerInputController>(FindObjectsSortMode.None);
        foreach (var c in controllers)
            if (c.IsGamepad()) return true;

        // Si pas de controller actif, check le dernier device utilisé
        return UnityEngine.InputSystem.Gamepad.current != null &&
            UnityEngine.InputSystem.Gamepad.current.wasUpdatedThisFrame;
    }

    private void EnsureRebindController(string deviceId)
    {
        if (_rebindControllers.ContainsKey(deviceId) && _rebindControllers[deviceId] != null)
            return;

        // Recharger le profil frais depuis PlayerPrefs
        _profiles[deviceId] = Load(deviceId);

        var go = new GameObject($"RebindController_{deviceId}");
        go.transform.SetParent(transform);
        var controller = go.AddComponent<RebindController>();
        controller.Initialize(inputActionAsset, _profiles[deviceId].bindingOverridesJson);
        _rebindControllers[deviceId] = controller;
    }
}
