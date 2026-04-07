using UnityEngine;

public class EnemyActionSound : MonoBehaviour
{
    [Header("Clips")]
    [SerializeField] private AudioClip axeHitClip;

    [Header("3D Sound")]
    [SerializeField] private float minSoundDistance = 1f;
    [SerializeField] private float maxSoundDistance = 20f;

    private GameLoopSoundSetting _soundSetting;
    private AudioSource _audioSource;
    private bool _isRunningSoundPlaying = false;

    private void Awake()
    {
        _audioSource = GetComponent<AudioSource>();

        _audioSource.playOnAwake = false;
        _audioSource.loop = true;
        _audioSource.spatialBlend = 1f;
        _audioSource.minDistance = minSoundDistance;
        _audioSource.maxDistance = maxSoundDistance;
        _audioSource.rolloffMode = AudioRolloffMode.Logarithmic;
    }

    private void Start()
    {
        if (GameLoop.Instance != null)
        {
            _soundSetting = GameLoop.Instance.GetComponent<GameLoopSoundSetting>();
        }
    }


    public void HandleAxeHitSound()
    {
        if (_soundSetting == null) return;

        if (axeHitClip == null) return;

        float volume = _soundSetting.GetSwordAttackVolumeNormalized();
        SpatialSfxPlayer.PlayClipAtPosition(
            axeHitClip,
            transform.position,
            volume,
            minSoundDistance,
            maxSoundDistance
            );
    }
}
