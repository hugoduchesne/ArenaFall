using UnityEngine;

[CreateAssetMenu(fileName = "AvatarData", menuName = "Game/Avatar Data")]
public class AvatarData : ScriptableObject
{
    public string avatarId;
    public string displayName;
    public Sprite thumbnail;

    [Range(0.5f, 2f)]
    public float defaultScale = 1f;

    // Names of each mesh layer (index matches avatarLayers[] in AvatarManager).
    // Bit i of a layer mask is 1 when layer i is active.
    public string[] layerNames = { "Body", "Armor", "Cape" };

    // Which layers are visible by default (bitmask).
    public int defaultLayerMask = 1;

    // Color regions the user can customize.
    public AvatarColorRegion[] colorRegions;
}

[System.Serializable]
public class AvatarColorRegion
{
    public string regionName;

    // Index into AvatarManager.avatarLayers whose Renderer receives the color.
    public int rendererLayerIndex;

    // Shader property name — "_BaseColor" for URP Lit.
    public string materialPropertyName = "_BaseColor";

    // Preset color swatches the user can pick from.
    public Color[] palette =
    {
        new Color(0.95f, 0.92f, 0.86f), // Ivory
        new Color(0.85f, 0.56f, 0.35f), // Tan
        new Color(0.40f, 0.24f, 0.13f), // Brown
        new Color(0.10f, 0.10f, 0.10f), // Black
        new Color(0.22f, 0.35f, 0.72f), // Blue
        new Color(0.72f, 0.22f, 0.22f), // Red
        new Color(0.22f, 0.65f, 0.28f), // Green
        new Color(0.85f, 0.72f, 0.10f), // Gold
    };

    public int defaultPaletteIndex;
}
