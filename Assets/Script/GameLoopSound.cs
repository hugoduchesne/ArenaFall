using System.Collections;
using UnityEngine;

public class GameLoopSound : MonoBehaviour
{
    [Header("Music Clips")]
    [SerializeField] private AudioClip round1MusicClip;
    [SerializeField] private AudioClip round2MusicClip;
    [SerializeField] private AudioClip round3MusicClip;

    [Header("Ambient Clip")]
    [SerializeField] private AudioClip ambientClip;

    [Header("Fade")]
    [SerializeField] private float musicFadeDuration = 1.5f;

    private GameLoopSoundSetting _soundSetting;

    private AudioSource _musicSourceA;
    private AudioSource _musicSourceB;
    private AudioSource _activeMusicSource;
    private AudioSource _nextMusicSource;

    private AudioSource _ambientSource;

    private Coroutine _musicFadeCoroutine;

    private void Awake()
    {
        _soundSetting = GetComponent<GameLoopSoundSetting>();

        AudioSource[] sources = GetComponents<AudioSource>();

        if (sources.Length >= 3)
        {
            _musicSourceA = sources[0];
            _musicSourceB = sources[1];
            _ambientSource = sources[2];
        }
        else
        {
            _musicSourceA = gameObject.AddComponent<AudioSource>();
            _musicSourceB = gameObject.AddComponent<AudioSource>();
            _ambientSource = gameObject.AddComponent<AudioSource>();
        }

        SetupMusicSource(_musicSourceA);
        SetupMusicSource(_musicSourceB);
        SetupAmbientSource();

        _activeMusicSource = _musicSourceA;
        _nextMusicSource = _musicSourceB;
    }

    private void Start()
    {
        HandleAmbientSound();
        HandleMusicRound1();
    }

    private void SetupMusicSource(AudioSource source)
    {
        source.playOnAwake = false;
        source.loop = true;
        source.spatialBlend = 0f;
        source.rolloffMode = AudioRolloffMode.Logarithmic;
        source.volume = 0f;
    }

    private void SetupAmbientSource()
    {
        _ambientSource.playOnAwake = false;
        _ambientSource.loop = true;
        _ambientSource.spatialBlend = 0f;
        _ambientSource.rolloffMode = AudioRolloffMode.Logarithmic;
    }

    public void HandleAmbientSound()
    {
        if (ambientClip == null || _soundSetting == null)
            return;

        _ambientSource.clip = ambientClip;
        _ambientSource.volume = _soundSetting.GetAmbientWindSoundVolumeNormalized();

        if (!_ambientSource.isPlaying)
        {
            _ambientSource.Play();
        }
    }

    public void HandleMusicRound1()
    {
        PlayMusic(round1MusicClip);
    }

    public void HandleMusicRound2()
    {
        PlayMusic(round2MusicClip);
    }

    public void HandleMusicRound3()
    {
        PlayMusic(round3MusicClip);
    }

    public void HandleMusicForRound(int round)
    {
        switch (round)
        {
            case 1:
                HandleMusicRound1();
                break;
            case 2:
                HandleMusicRound2();
                break;
            case 3:
                HandleMusicRound3();
                break;
        }
    }

    private void PlayMusic(AudioClip clip)
    {
        if (clip == null || _soundSetting == null)
            return;

        if (_activeMusicSource.clip == clip && _activeMusicSource.isPlaying)
        {
            _activeMusicSource.volume = _soundSetting.GetMusicVolumeNormalized();
            return;
        }

        if (_musicFadeCoroutine != null)
        {
            StopCoroutine(_musicFadeCoroutine);
        }

        _musicFadeCoroutine = StartCoroutine(CrossfadeMusic(clip));
    }

    private IEnumerator CrossfadeMusic(AudioClip newClip)
    {
        float targetVolume = _soundSetting.GetMusicVolumeNormalized();

        _nextMusicSource.clip = newClip;
        _nextMusicSource.volume = 0f;
        _nextMusicSource.Play();

        float elapsed = 0f;

        while (elapsed < musicFadeDuration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / musicFadeDuration);

            _activeMusicSource.volume = Mathf.Lerp(targetVolume, 0f, t);
            _nextMusicSource.volume = Mathf.Lerp(0f, targetVolume, t);

            yield return null;
        }

        _activeMusicSource.Stop();
        _activeMusicSource.volume = 0f;

        AudioSource oldActive = _activeMusicSource;
        _activeMusicSource = _nextMusicSource;
        _nextMusicSource = oldActive;

        _activeMusicSource.volume = targetVolume;
        _musicFadeCoroutine = null;
    }

    public void RefreshVolumes()
    {
        if (_soundSetting == null)
            return;

        _activeMusicSource.volume = _soundSetting.GetMusicVolumeNormalized();
        _ambientSource.volume = _soundSetting.GetAmbientWindSoundVolumeNormalized();
    }
}