using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

public class RebindController : MonoBehaviour
{
    private InputActionAsset _actions;

    public void Initialize(InputActionAsset sourceAsset, string bindingOverridesJson)
    {
        _actions = Instantiate(sourceAsset);

        if (!string.IsNullOrEmpty(bindingOverridesJson))
            _actions.LoadBindingOverridesFromJson(bindingOverridesJson);

        _actions.Enable();
    }

    public void StartRebind(EAction action, int bindingIndex, Action onComplete, Action onCancel, string group = "")
    {
        var inputAction = GetAction(action);
        if (inputAction == null) return;

        // Trouver le vrai index dans le tableau en sautant les composites
        int realIndex = -1;
        if (!string.IsNullOrEmpty(group))
        {
            int groupIndex = 0;
            for (int i = 0; i < inputAction.bindings.Count; i++)
            {
                var binding = inputAction.bindings[i];
                if (binding.isComposite) continue;
                if (!binding.groups.Contains(group)) continue;

                if (groupIndex == bindingIndex)
                {
                    realIndex = i;
                    break;
                }
                groupIndex++;
            }
        }
        else
        {
            realIndex = bindingIndex;
        }

        if (realIndex < 0)
        {
            Debug.LogWarning($"Binding index {bindingIndex} not found for group {group}");
            onCancel?.Invoke();
            return;
        }

        inputAction.Disable();

        var rebind = inputAction.PerformInteractiveRebinding(realIndex)
            .WithCancelingThrough("<Keyboard>/escape");

        var bindingGroup = inputAction.bindings[realIndex].groups;
        if (bindingGroup.Contains("Gamepad"))
        {
            rebind
                .WithControlsExcluding("<Keyboard>")
                .WithControlsExcluding("<Mouse>")
                .WithControlsHavingToMatchPath("<Gamepad>");
        }
        else
        {
            rebind.WithControlsExcluding("<Gamepad>");
        }

        rebind
            .OnComplete(op =>
            {
                op.Dispose();
                inputAction.Enable();
                onComplete?.Invoke();
            })
            .OnCancel(op =>
            {
                op.Dispose();
                inputAction.Enable();
                onCancel?.Invoke();
            })
            .Start();
    }

    private static readonly Dictionary<string, string> FriendlyNames = new()
    {
        // Gamepad
        { "buttonSouth",    "A (Cross)" },
        { "buttonNorth",    "Y (Triangle)" },
        { "buttonEast",     "B (Circle)" },
        { "buttonWest",     "X (Square)" },
        { "rightTrigger",   "RT (R2)" },
        { "leftTrigger",    "LT (L2)" },
        { "rightShoulder",  "RB (R1)" },
        { "leftShoulder",   "LB (L1)" },
        { "start",          "Start (Options)" },
        { "select",         "Select (Share)" },

        // Mouse
        { "leftButton",     "LMB" },
        { "rightButton",    "RMB" },
        { "middleButton",   "MMB" },
    };

    public string GetBindingDisplayString(EAction action, int bindingIndex, string group = "")
    {
        var inputAction = GetAction(action);
        if (inputAction == null) return string.Empty;

        if (!string.IsNullOrEmpty(group))
        {
            int groupIndex = 0;
            for (int i = 0; i < inputAction.bindings.Count; i++)
            {
                var binding = inputAction.bindings[i];

                // Sauter les composites
                if (binding.isComposite) continue;
                if (!binding.groups.Contains(group)) continue;

                if (groupIndex == bindingIndex)
                {
                    var path = binding.effectivePath;
                    var controlName = path.Contains("/")
                        ? path.Substring(path.LastIndexOf('/') + 1)
                        : path;

                    return FriendlyNames.TryGetValue(controlName, out var friendly)
                        ? friendly
                        : InputControlPath.ToHumanReadableString(
                            path,
                            InputControlPath.HumanReadableStringOptions.OmitDevice);
                }
                groupIndex++;
            }
            return string.Empty;
        }

        if (bindingIndex < 0 || bindingIndex >= inputAction.bindings.Count) return string.Empty;
        return inputAction.GetBindingDisplayString(bindingIndex);
    }

    public string SaveOverrides()
    {
        return _actions.SaveBindingOverridesAsJson();
    }

    private InputAction GetAction(EAction action)
    {
        return action switch
        {
            EAction.Move        => _actions["Move"],
            EAction.ComboAttack => _actions["Attack"],
            EAction.FireBall    => _actions["FireBall"],
            EAction.Pause       => _actions["Pause"],
            _                   => null
        };
    }

    private void OnDestroy()
    {
        _actions?.Disable();
    }
}
