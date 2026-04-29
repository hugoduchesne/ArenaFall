using System.Collections;
using UnityEngine;

/// Applied to the Player prefab.
/// Reads avatar customization from PlayerPrefs and applies mesh layers, colors, and scale.
public class AvatarManager : MonoBehaviour
{
    // One entry per character model — the top-level GameObject to activate/deactivate.
    [SerializeField] private GameObject[] avatarModelRoots;

    // Optional manual override for pivot-to-feet distance (leave 0 to use auto-measured value).
    [SerializeField] private float[] pivotOffsetOverrides;

    // Ordered list of mesh-layer GameObjects (Body, Armor, Cape, …) across ALL models.
    // Set these in the Inspector to point to the SkinnedMeshRenderer children.
    [SerializeField] private GameObject[] avatarLayers;

    // 0 = Player 1, 1 = Player 2.
    [SerializeField] private int playerIndex;

    public event System.Action<Animator>   OnAnimatorChanged;
    public event System.Action<Transform>  OnVisualChanged;

    public void SetPlayerIndex(int index) => playerIndex = index;

    private Vector3[] _originalModelLocalPositions;
    private float[]   _pivotOffsets; // distance from model root pivot to mesh bottom at scale=1

    private void Awake()
    {
        if (avatarModelRoots == null) return;
        _originalModelLocalPositions = new Vector3[avatarModelRoots.Length];
        for (int i = 0; i < avatarModelRoots.Length; i++)
            if (avatarModelRoots[i] != null)
                _originalModelLocalPositions[i] = avatarModelRoots[i].transform.localPosition;
    }

    private IEnumerator Start()
    {
        // Activate all roots so SMR bounds are computed, then measure pivot offsets.
        if (avatarModelRoots != null)
            foreach (var root in avatarModelRoots)
                if (root != null) root.SetActive(true);

        // Wait 3 frames — Humanoid rigs need a couple of frames for bone transforms to initialize.
        yield return null;
        yield return null;
        yield return null;

        CachePivotOffsets();

        // Deactivate all — LoadAndApply will activate only the selected one.
        if (avatarModelRoots != null)
            foreach (var root in avatarModelRoots)
                if (root != null) root.SetActive(false);

        LoadAndApply();
    }

    private void CachePivotOffsets()
    {
        if (avatarModelRoots == null) return;
        _pivotOffsets = new float[avatarModelRoots.Length];
        for (int i = 0; i < avatarModelRoots.Length; i++)
        {
            // Manual override takes priority.
            if (pivotOffsetOverrides != null && i < pivotOffsetOverrides.Length && pivotOffsetOverrides[i] != 0f)
            {
                _pivotOffsets[i] = pivotOffsetOverrides[i];
                continue;
            }

            if (avatarModelRoots[i] == null) continue;

            // Find all SMRs and take the lowest Y across all meshes.
            var smrs = avatarModelRoots[i].GetComponentsInChildren<SkinnedMeshRenderer>(true);
            if (smrs.Length == 0) continue;

            float minY = float.MaxValue;
            foreach (var smr in smrs)
            {
                float v = smr.bounds.min.y;
                if (!float.IsNaN(v) && !float.IsInfinity(v))
                    minY = Mathf.Min(minY, v);
            }

            if (minY == float.MaxValue)
            {
                Debug.LogWarning($"[AvatarManager] Model {i} bounds are NaN — set Pivot Offset Overrides[{i}] manually in the Inspector.");
                continue;
            }

            _pivotOffsets[i] = avatarModelRoots[i].transform.position.y - minY;
            Debug.Log($"[AvatarManager] Model {i} pivot_offset = {_pivotOffsets[i]:F4} (root Y={avatarModelRoots[i].transform.position.y:F4}, mesh minY={minY:F4})");
        }
    }

    // Loads the saved avatar customization from PlayerPrefs and applies it.
    public void LoadAndApply()
    {
        string json = PlayerPrefs.GetString(PrefsKey(playerIndex), "");

        if (string.IsNullOrEmpty(json))
        {
            ApplyFirstAvailable();
            return;
        }

        var save = JsonUtility.FromJson<AvatarSaveData>(json);
        var avatar = LoadAvatarById(save.avatarId);
        if (avatar == null) { ApplyFirstAvailable(); return; }

        int[] colorIndices = (save.colorIndices != null && save.colorIndices.Length > 0)
            ? save.colorIndices
            : GetDefaultColorIndices(avatar);

        ApplyAvatar(avatar, save.layerMask, colorIndices, save.scale);
    }

    private void ApplyFirstAvailable()
    {
        var all = Resources.LoadAll<AvatarData>("Avatars");
        if (all.Length == 0) return;
        var avatar = all[0];
        ApplyAvatar(avatar, GetDefaultLayerMask(avatar), GetDefaultColorIndices(avatar), avatar.defaultScale);
    }

    // Applies a full avatar configuration to this player's renderers.
    public void ApplyAvatar(AvatarData data, int mask, int[] colorIndices, float scale)
    {
        // Layer mask — enable/disable each mesh child.
        // Activate the correct model root, deactivate all others.
        if (avatarModelRoots != null)
            for (int i = 0; i < avatarModelRoots.Length; i++)
                if (avatarModelRoots[i] != null)
                    avatarModelRoots[i].SetActive(i == data.modelIndex);

        // Notify movement/attack scripts of the new active Animator and visual root.
        if (avatarModelRoots != null && data.modelIndex < avatarModelRoots.Length)
        {
            var activeRoot = avatarModelRoots[data.modelIndex];
            if (activeRoot != null)
            {
                var anim = activeRoot.GetComponentInChildren<Animator>(true);
                if (anim != null) OnAnimatorChanged?.Invoke(anim);
                OnVisualChanged?.Invoke(activeRoot.transform);
            }
        }

        // Reset all layers to active (inactive model roots already hide their children).
        foreach (var layer in avatarLayers)
            if (layer != null) layer.SetActive(true);

        // Apply only the toggleable layers declared by this avatar.
        Debug.Log($"[AvatarManager] Applying avatar '{data.displayName}', model={data.modelIndex}, mask={mask}, scale={scale}");
        if (data.layerToggles != null)
        {
            for (int i = 0; i < data.layerToggles.Length; i++)
            {
                bool active = (mask & (1 << i)) != 0;
                int  idx    = data.layerToggles[i].layerIndex;
                if (idx < avatarLayers.Length && avatarLayers[idx] != null)
                    avatarLayers[idx].SetActive(active);
            }
        }

        // Scale the active model root and compensate Y so feet stay on the ground.
        // Formula: y_new = y0 + pivot_offset × (scale - 1)
        if (avatarModelRoots != null && data.modelIndex < avatarModelRoots.Length)
        {
            var activeRoot = avatarModelRoots[data.modelIndex];
            if (activeRoot != null)
            {
                activeRoot.transform.localScale = Vector3.one * scale;
                float y0          = _originalModelLocalPositions[data.modelIndex].y;
                float pivotOffset = _pivotOffsets != null ? _pivotOffsets[data.modelIndex] : 0f;
                float newY        = y0 + pivotOffset * (scale - 1f);
                if (!float.IsNaN(newY))
                {
                    var pos = activeRoot.transform.localPosition;
                    pos.y   = newY;
                    activeRoot.transform.localPosition = pos;
                }
            }
        }

        // Colors via MaterialPropertyBlock (avoids creating new Material instances).
        var propBlock = new MaterialPropertyBlock();
        for (int i = 0; i < data.colorRegions.Length; i++)
        {
            if (i >= colorIndices.Length) break;
            var region = data.colorRegions[i];
            if (region.palette == null || region.palette.Length == 0) continue;

            int paletteIdx = Mathf.Clamp(colorIndices[i], 0, region.palette.Length - 1);
            Color color = region.palette[paletteIdx];
            color.a = 1f; // force alpha — _AlphaClip on the Knight shader discards pixels with alpha < 0.7

            if (region.rendererLayerIndex >= avatarLayers.Length) continue;
            var layerGO = avatarLayers[region.rendererLayerIndex];
            if (layerGO == null) continue;

            var rend = layerGO.GetComponent<Renderer>();
            if (rend == null) continue;

            rend.GetPropertyBlock(propBlock);
            propBlock.SetColor(region.materialPropertyName, color);
            rend.SetPropertyBlock(propBlock);
        }
    }

    // --- Static helpers used by AvatarPanel ---

    public static int GetDefaultLayerMask(AvatarData data)
    {
        int mask = 0;
        if (data.layerToggles == null) return mask;
        for (int i = 0; i < data.layerToggles.Length; i++)
            if (data.layerToggles[i].defaultVisible)
                mask |= (1 << i);
        return mask;
    }

    public static int[] GetDefaultColorIndices(AvatarData data)
    {
        var indices = new int[data.colorRegions.Length];
        for (int i = 0; i < indices.Length; i++)
            indices[i] = data.colorRegions[i].defaultPaletteIndex;
        return indices;
    }

    public static void SaveToPrefs(int playerIndex, AvatarData data, int mask, int[] colorIndices, float scale)
    {
        var save = new AvatarSaveData
        {
            avatarId     = data.avatarId,
            layerMask    = mask,
            colorIndices = colorIndices,
            scale        = scale
        };
        PlayerPrefs.SetString(PrefsKey(playerIndex), JsonUtility.ToJson(save));
        PlayerPrefs.Save();
    }

    public static AvatarData LoadAvatarById(string id)
    {
        foreach (var a in Resources.LoadAll<AvatarData>("Avatars"))
            if (a.avatarId == id) return a;
        return null;
    }

    private static string PrefsKey(int playerIndex) => $"avatar_p{playerIndex}";

    // Serialization wrapper stored in PlayerPrefs as JSON.
    [System.Serializable]
    public class AvatarSaveData
    {
        public string avatarId;
        public int    layerMask;
        public int[]  colorIndices;
        public float  scale;
    }
}
