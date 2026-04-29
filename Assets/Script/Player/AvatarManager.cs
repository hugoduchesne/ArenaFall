using UnityEngine;

/// Applied to the Player prefab.
/// Reads avatar customization from PlayerPrefs and applies mesh layers, colors, and scale.
public class AvatarManager : MonoBehaviour
{
    // Ordered list of mesh-layer GameObjects (Body, Armor, Cape, …).
    // Set these in the Inspector to point to the SkinnedMeshRenderer children.
    [SerializeField] private GameObject[] avatarLayers;

    // Root transform of the visual mesh — used for scale modification.
    [SerializeField] private Transform visual;

    // 0 = Player 1, 1 = Player 2.
    [SerializeField] private int playerIndex;

    private Vector3 _originalVisualLocalPos;

    private void Awake()
    {
        if (visual != null)
            _originalVisualLocalPos = visual.localPosition;
    }

    private void Start()
    {
        LoadAndApply();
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
        ApplyAvatar(avatar, avatar.defaultLayerMask, GetDefaultColorIndices(avatar), avatar.defaultScale);
    }

    // Applies a full avatar configuration to this player's renderers.
    public void ApplyAvatar(AvatarData data, int mask, int[] colorIndices, float scale)
    {
        // Layer mask — enable/disable each mesh child.
        Debug.Log($"[AvatarManager] Applying avatar '{data.displayName}', mask={mask}, layers={avatarLayers.Length}, scale={scale}");
        for (int i = 0; i < avatarLayers.Length; i++)
        {
            bool active = (mask & (1 << i)) != 0;
            Debug.Log($"[AvatarManager] Layer {i} ({(avatarLayers[i] != null ? avatarLayers[i].name : "null")}) → {active}");
            if (avatarLayers[i] != null)
                avatarLayers[i].SetActive(active);
        }

        // Scale the visual root, keeping local Y position fixed so feet stay grounded.
        if (visual != null)
        {
            visual.localScale = Vector3.one * scale;
            var pos = visual.localPosition;
            pos.y = _originalVisualLocalPos.y;
            visual.localPosition = pos;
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
