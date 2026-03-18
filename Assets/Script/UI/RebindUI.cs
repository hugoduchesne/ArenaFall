using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class RebindUI : MonoBehaviour
{
    [SerializeField] private Transform _actionRowContainer;
    [SerializeField] private GameObject _actionRowPrefab;
    [SerializeField] private Slider _sensitivitySlider;
    [SerializeField] private Toggle _invertXToggle;
    [SerializeField] private Toggle _invertYToggle;
    [SerializeField] private Button _resetAllButton;
    [SerializeField] private GameObject _listeningLabel;
    [SerializeField] private Dropdown _deviceDropdown;

    private void Start()
    {
        _sensitivitySlider.minValue = 0.1f;
        _sensitivitySlider.maxValue = 3.0f;

        _sensitivitySlider.onValueChanged.AddListener(OnSensitivityChanged);
        _invertXToggle.onValueChanged.AddListener(OnInvertXChanged);
        _invertYToggle.onValueChanged.AddListener(OnInvertYChanged);
        _resetAllButton.onClick.AddListener(OnResetAll);
        _deviceDropdown.onValueChanged.AddListener(OnDeviceSelected);

        RefreshDeviceList();
        PopulateActionRows();
        RefreshAxisControls();
    }

    private void PopulateActionRows()
    {
        // Une ligne par action non-Move (rebind direct sur binding 0)
        foreach (EAction action in System.Enum.GetValues(typeof(EAction)))
        {
            if (action == EAction.Move) continue;
            CreateActionRow(action, 0);
        }

        // Lignes pour les composantes du composite 2D Vector
        CreateActionRow(EAction.Move, 1, "Haut");
        CreateActionRow(EAction.Move, 2, "Bas");
        CreateActionRow(EAction.Move, 3, "Gauche");
        CreateActionRow(EAction.Move, 4, "Droite");
    }

    private void CreateActionRow(EAction action, int bindingIndex, string label = null)
    {
        if (_actionRowPrefab == null || _actionRowContainer == null) return;

        GameObject row = Instantiate(_actionRowPrefab, _actionRowContainer);
        Text[] texts = row.GetComponentsInChildren<Text>();
        Button btn = row.GetComponentInChildren<Button>();

        string actionLabel = label ?? action.ToString();
        if (texts.Length > 0) texts[0].text = actionLabel;

        if (btn != null)
        {
            Text btnText = btn.GetComponentInChildren<Text>();
            if (btnText != null)
                btnText.text = InputManager.Instance.GetBindingDisplayString(action, bindingIndex);
            btn.onClick.AddListener(() => OnRebindButtonClicked(action, bindingIndex, btn));
        }
    }

    private void OnRebindButtonClicked(EAction action, int bindingIndex, Button btn)
    {
        btn.GetComponentInChildren<Text>().text = "...";
        _listeningLabel.SetActive(true);
        InputManager.Instance.StartRebind(action, bindingIndex, () =>
        {
            _listeningLabel.SetActive(false);
            btn.GetComponentInChildren<Text>().text =
                InputManager.Instance.GetBindingDisplayString(action, bindingIndex);
        });
    }

    private void RefreshDeviceList()
    {
        var options = new List<string> { "Clavier & Souris" };
        foreach (var gamepad in Gamepad.all)
            options.Add(gamepad.displayName);
        _deviceDropdown.ClearOptions();
        _deviceDropdown.AddOptions(options);
    }

    private void OnDeviceSelected(int index)
    {
        if (index == 0)
            InputManager.Instance.SwitchDevice("<Keyboard>");
        else if (index - 1 < Gamepad.all.Count)
            InputManager.Instance.SwitchDevice(Gamepad.all[index - 1].path);
        else
            ShowError("Manette non disponible");
    }

    private void RefreshAxisControls()
    {
        AxisSettings current = InputManager.Instance.GetAxisSettings();
        _sensitivitySlider.value = current.sensitivity;
        _invertXToggle.isOn = current.invertX;
        _invertYToggle.isOn = current.invertY;
    }

    private void OnSensitivityChanged(float value)
    {
        AxisSettings s = InputManager.Instance.GetAxisSettings();
        s.sensitivity = value;
        InputManager.Instance.SetAxisSettings(s);
    }

    private void OnInvertXChanged(bool value)
    {
        AxisSettings s = InputManager.Instance.GetAxisSettings();
        s.invertX = value;
        InputManager.Instance.SetAxisSettings(s);
    }

    private void OnInvertYChanged(bool value)
    {
        AxisSettings s = InputManager.Instance.GetAxisSettings();
        s.invertY = value;
        InputManager.Instance.SetAxisSettings(s);
    }

    private void OnResetAll()
    {
        InputManager.Instance.ResetBindings();

        // Recréer les lignes avec les bindings réinitialisés
        foreach (Transform row in _actionRowContainer)
            Destroy(row.gameObject);
        PopulateActionRows();

        RefreshAxisControls();
    }

    private void ShowError(string message)
    {
        Debug.LogWarning($"[RebindUI] {message}");
    }
}
