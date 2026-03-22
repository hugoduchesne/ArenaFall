using UnityEngine;
using System.Collections;

public class DamageFlash : MonoBehaviour
{
    [SerializeField] private Renderer[] renderers;
    [SerializeField] private Color flashColor = Color.red;
    [SerializeField] private float flashDuration = 0.12f;

    [Header("Emission")]
    [SerializeField] private bool useEmission = true;
    [SerializeField] private float emissionIntensity = 1.5f;

    [Header("Custom Player Shader")]
    [SerializeField] private string hitColorProperty = "_HitColor";
    [SerializeField] private string hitBlendProperty = "_HitBlend";

    private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
    private static readonly int ColorId = Shader.PropertyToID("_Color");
    private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");

    private int _hitColorId;
    private int _hitBlendId;

    private MaterialPropertyBlock[] _blocks;
    private FlashMode[] _modes;

    private Color[] _originalColors;
    private int[] _colorPropertyIds;
    private Color[] _originalEmissions;
    private Color[] _originalHitColors;
    private float[] _originalHitBlends;

    private Coroutine _flashCoroutine;

    private enum FlashMode
    {
        None,
        ClassicColor,
        CustomHit
    }

    private void Awake()
    {
        if (renderers == null || renderers.Length == 0)
        {
            renderers = GetComponentsInChildren<Renderer>(true);
        }

        _hitColorId = Shader.PropertyToID(hitColorProperty);
        _hitBlendId = Shader.PropertyToID(hitBlendProperty);

        int count = renderers.Length;

        _blocks = new MaterialPropertyBlock[count];
        _modes = new FlashMode[count];

        _originalColors = new Color[count];
        _colorPropertyIds = new int[count];
        _originalEmissions = new Color[count];
        _originalHitColors = new Color[count];
        _originalHitBlends = new float[count];

        for (int i = 0; i < count; i++)
        {
            _blocks[i] = new MaterialPropertyBlock();
            _colorPropertyIds[i] = -1;

            Renderer r = renderers[i];
            if (r == null || r.sharedMaterial == null)
            {
                _modes[i] = FlashMode.None;
                continue;
            }

            Material mat = r.sharedMaterial;

            bool hasCustomHit = mat.HasProperty(_hitColorId) && mat.HasProperty(_hitBlendId);

            if (hasCustomHit)
            {
                _modes[i] = FlashMode.CustomHit;
                _originalHitColors[i] = mat.GetColor(_hitColorId);
                _originalHitBlends[i] = mat.GetFloat(_hitBlendId);
            }
            else if (mat.HasProperty(ColorId))
            {
                _modes[i] = FlashMode.ClassicColor;
                _colorPropertyIds[i] = ColorId;
                _originalColors[i] = mat.GetColor(ColorId);

                if (mat.HasProperty(EmissionColorId))
                    _originalEmissions[i] = mat.GetColor(EmissionColorId);
                else
                    _originalEmissions[i] = Color.black;
            }
            else if (mat.HasProperty(BaseColorId))
            {
                _modes[i] = FlashMode.ClassicColor;
                _colorPropertyIds[i] = BaseColorId;
                _originalColors[i] = mat.GetColor(BaseColorId);

                if (mat.HasProperty(EmissionColorId))
                    _originalEmissions[i] = mat.GetColor(EmissionColorId);
                else
                    _originalEmissions[i] = Color.black;
            }
            else
            {
                _modes[i] = FlashMode.None;
                Debug.LogWarning(
                    $"{name} - Renderer {r.name} / Shader {mat.shader.name} n'a aucune propriété compatible de flash."
                );
            }
        }
    }

    public void Flash()
    {
        if (!isActiveAndEnabled)
            return;

        if (_flashCoroutine != null)
            StopCoroutine(_flashCoroutine);

        _flashCoroutine = StartCoroutine(FlashRoutine());
    }

    private IEnumerator FlashRoutine()
    {
        ApplyFlash(true);
        yield return new WaitForSeconds(flashDuration);
        ApplyFlash(false);
        _flashCoroutine = null;
    }

    private void ApplyFlash(bool flashOn)
    {
        for (int i = 0; i < renderers.Length; i++)
        {
            Renderer r = renderers[i];
            if (r == null)
                continue;

            r.GetPropertyBlock(_blocks[i]);

            switch (_modes[i])
            {
                case FlashMode.CustomHit:
                    _blocks[i].SetColor(_hitColorId, flashOn ? flashColor : _originalHitColors[i]);
                    _blocks[i].SetFloat(_hitBlendId, flashOn ? 1f : _originalHitBlends[i]);
                    break;

                case FlashMode.ClassicColor:
                    if (_colorPropertyIds[i] != -1)
                    {
                        _blocks[i].SetColor(
                            _colorPropertyIds[i],
                            flashOn ? flashColor : _originalColors[i]
                        );
                    }

                    if (useEmission && r.sharedMaterial != null && r.sharedMaterial.HasProperty(EmissionColorId))
                    {
                        Color emission = flashOn
                            ? flashColor * emissionIntensity
                            : _originalEmissions[i];

                        _blocks[i].SetColor(EmissionColorId, emission);
                    }
                    break;
            }

            r.SetPropertyBlock(_blocks[i]);
        }
    }

    [ContextMenu("Auto Fill Renderers")]
    private void AutoFillRenderers()
    {
        renderers = GetComponentsInChildren<Renderer>(true);
    }
}