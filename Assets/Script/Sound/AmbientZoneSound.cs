using UnityEngine;

[RequireComponent(typeof(AudioSource))]
public class AmbientZoneSound : MonoBehaviour
{
    [Header("Clip")]
    [SerializeField] private AudioClip ambientClip;

    [Header("3D Sound")]
    [SerializeField] private float minDistance = 3f;
    [SerializeField] private float maxDistance = 20f;

    private AudioSource _audioSource;
    private GameLoopSoundSetting _soundSetting;

    private void Awake()
    {
        _audioSource = GetComponent<AudioSource>();

        _audioSource.playOnAwake = false;
        _audioSource.loop = true;
        _audioSource.spatialBlend = 1f;
        _audioSource.minDistance = minDistance;
        _audioSource.maxDistance = maxDistance;
        _audioSource.rolloffMode = AudioRolloffMode.Logarithmic;
    }

    private void Start()
    {
        if (GameLoop.Instance != null)
        {
            _soundSetting = GameLoop.Instance.GetComponent<GameLoopSoundSetting>();
        }

        if (ambientClip == null)
            return;

        _audioSource.clip = ambientClip;
        RefreshVolume();
        _audioSource.Play();
    }

    public void RefreshVolume()
    {
        if (_soundSetting == null)
            return;

        _audioSource.volume = _soundSetting.GetAmbientLavaSoundVolumeNormalized();
    }
    
    public void PauseSound()
    {
        if (_audioSource != null && _audioSource.isPlaying)
            _audioSource.Pause();
    }

    public void ResumeSound()
    {
        if (_audioSource != null)
            _audioSource.UnPause();
    }

    public void StopSound()
    {
        if (_audioSource != null)
            _audioSource.Stop();
    }
}