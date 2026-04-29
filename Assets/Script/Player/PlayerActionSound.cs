using UnityEngine;

[RequireComponent(typeof(AudioSource))]
public class PlayerActionSound : MonoBehaviour
{
    [Header("Clips")]
    [SerializeField] private AudioClip runningClip;
    [SerializeField] private AudioClip swordHitClip;

    [Header("3D Sound")]
    [SerializeField] private float minSoundDistance = 2f;
    [SerializeField] private float maxSoundDistance = 50f;

    private GameLoopSoundSetting _soundSetting;
    private AudioSource _audioSource;
    private bool _isRunningSoundPlaying = false;
    private PlayerInfo _playerInfo;

    private void Awake()
    {
        _audioSource = GetComponent<AudioSource>();
        _playerInfo = GetComponentInParent<PlayerInfo>();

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

    private void Update()
    {
        if (_playerInfo.GetIsAttacking())
        {
            StopRunningSound();
        }
    }

    public void HandleRunningSound(bool isMoving, bool isDead)
    {
        if (runningClip == null)
            return;

        if (_soundSetting == null)
            return;

        float volume = _soundSetting.GetPlayerRunningVolumeNormalized();

        if (isDead)
        {
            StopRunningSound();
        }

        if (isMoving)
        {
            if (!_isRunningSoundPlaying)
            {
                _audioSource.clip = runningClip;
                _audioSource.volume = volume;
                _audioSource.pitch = 1f;
                _audioSource.time = 0.02f;
                _audioSource.Play();

                _isRunningSoundPlaying = true;
            }
            else
            {
                _audioSource.volume = volume;
            }
        }
        else
        {
            StopRunningSound();
        }
    }

    public void StopRunningSound()
    {
        _audioSource.Stop();
        _isRunningSoundPlaying = false;
    }


    public void HandleSwordHitSound()
    {
        if (_soundSetting == null) return;

        if (swordHitClip == null) return;

        float volume = _soundSetting.GetEnemyAttackVolumeNormalized();
        SpatialSfxPlayer.PlayClipAtPosition(
            swordHitClip,
            transform.position,
            volume,
            minSoundDistance,
            maxSoundDistance
            );
    }
}