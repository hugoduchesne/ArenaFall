using System.Collections;
using UnityEngine;

[RequireComponent(typeof(GameLoopSoundSetting))]
public class GameLoopSound : MonoBehaviour
{
    [Header("Round 1 Music Cannal")]
    [SerializeField] private AudioClip round1BaseClip;
    [SerializeField] private AudioClip round1TensionClip;
    [SerializeField] private AudioClip round1CombatClip;

    [Header("Round 2 Music Cannal")]
    [SerializeField] private AudioClip round2BaseClip;
    [SerializeField] private AudioClip round2TensionClip;
    [SerializeField] private AudioClip round2CombatClip;

    [Header("Round 3 Music Cannal")]
    [SerializeField] private AudioClip round3BaseClip;
    [SerializeField] private AudioClip round3TensionClip;
    [SerializeField] private AudioClip round3CombatClip;

    [Header("Ambient Clip")]
    [SerializeField] private AudioClip ambientClip;

    [Header("Fade")]
    [SerializeField] private float musicFadeDuration = 1.5f;
    [SerializeField] private float channelLerpSpeed = 1.5f;

    private GameLoopSoundSetting _soundSetting;

    private AudioSource _baseSourceA;
    private AudioSource _tensionSourceA;
    private AudioSource _combatSourceA;

    private AudioSource _baseSourceB;
    private AudioSource _tensionSourceB;
    private AudioSource _combatSourceB;

    private AudioSource _ambientSource;

    private bool _usingSetA = true;
    private Coroutine _musicFadeCoroutine;

    private float _baseTarget = 1f;
    private float _tensionTarget = 0f;
    private float _combatTarget = 0f;

    private void Awake()
    {
        _soundSetting = GetComponent<GameLoopSoundSetting>();

        _baseSourceA = gameObject.AddComponent<AudioSource>();
        _tensionSourceA = gameObject.AddComponent<AudioSource>();
        _combatSourceA = gameObject.AddComponent<AudioSource>();

        _baseSourceB = gameObject.AddComponent<AudioSource>();
        _tensionSourceB = gameObject.AddComponent<AudioSource>();
        _combatSourceB = gameObject.AddComponent<AudioSource>();

        _ambientSource = gameObject.AddComponent<AudioSource>();

        SetupMusicSource(_baseSourceA);
        SetupMusicSource(_tensionSourceA);
        SetupMusicSource(_combatSourceA);

        SetupMusicSource(_baseSourceB);
        SetupMusicSource(_tensionSourceB);
        SetupMusicSource(_combatSourceB);

        SetupAmbientSource();
    }

    private void Start()
    {
        HandleAmbientSound();
        HandleMusicForRound(1);
        SetCalmMix();
    }

    private void Update()
    {
        if (_soundSetting == null)
            return;

        float masterMusicVolume = _soundSetting.GetMusicVolumeNormalized();

        AudioSource activeBase = GetActiveBaseSource();
        AudioSource activeTension = GetActiveTensionSource();
        AudioSource activeCombat = GetActiveCombatSource();

        activeBase.volume = Mathf.MoveTowards(
            activeBase.volume,
            _baseTarget * masterMusicVolume,
            channelLerpSpeed * Time.deltaTime
        );

        activeTension.volume = Mathf.MoveTowards(
            activeTension.volume,
            _tensionTarget * masterMusicVolume,
            channelLerpSpeed * Time.deltaTime
        );

        activeCombat.volume = Mathf.MoveTowards(
            activeCombat.volume,
            _combatTarget * masterMusicVolume,
            channelLerpSpeed * Time.deltaTime
        );

        _ambientSource.volume = _soundSetting.GetAmbientWindSoundVolumeNormalized();
    }

    private void SetupMusicSource(AudioSource source)
    {
        source.playOnAwake = false;
        source.loop = true;
        source.spatialBlend = 0f;
        source.volume = 0f;
    }

    private void SetupAmbientSource()
    {
        _ambientSource.playOnAwake = false;
        _ambientSource.loop = true;
        _ambientSource.spatialBlend = 0f;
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

    public void HandleMusicForRound(int round)
    {
        AudioClip baseClip = null;
        AudioClip tensionClip = null;
        AudioClip combatClip = null;

        switch (round)
        {
            case 1:
                baseClip = round1BaseClip;
                tensionClip = round1TensionClip;
                combatClip = round1CombatClip;
                break;

            case 2:
                baseClip = round2BaseClip;
                tensionClip = round2TensionClip;
                combatClip = round2CombatClip;
                break;

            case 3:
                baseClip = round3BaseClip;
                tensionClip = round3TensionClip;
                combatClip = round3CombatClip;
                break;
        }

        if (_musicFadeCoroutine != null)
        {
            StopCoroutine(_musicFadeCoroutine);
        }

        _musicFadeCoroutine = StartCoroutine(CrossfadeMusicSet(baseClip, tensionClip, combatClip));
    }

    private IEnumerator CrossfadeMusicSet(AudioClip newBase, AudioClip newTension, AudioClip newCombat)
    {
        if (_soundSetting == null)
            yield break;

        AudioSource oldBase = GetActiveBaseSource();
        AudioSource oldTension = GetActiveTensionSource();
        AudioSource oldCombat = GetActiveCombatSource();

        AudioSource newBaseSource = GetInactiveBaseSource();
        AudioSource newTensionSource = GetInactiveTensionSource();
        AudioSource newCombatSource = GetInactiveCombatSource();

        float musicVolume = _soundSetting.GetMusicVolumeNormalized();

        newBaseSource.clip = newBase;
        newTensionSource.clip = newTension;
        newCombatSource.clip = newCombat;

        newBaseSource.volume = 0f;
        newTensionSource.volume = 0f;
        newCombatSource.volume = 0f;

        if (newBase != null) newBaseSource.Play();
        if (newTension != null) newTensionSource.Play();
        if (newCombat != null) newCombatSource.Play();

        float elapsed = 0f;

        while (elapsed < musicFadeDuration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / musicFadeDuration);

            float oldMix = 1f - t;
            float newMix = t;

            oldBase.volume = _baseTarget * musicVolume * oldMix;
            oldTension.volume = _tensionTarget * musicVolume * oldMix;
            oldCombat.volume = _combatTarget * musicVolume * oldMix;

            newBaseSource.volume = _baseTarget * musicVolume * newMix;
            newTensionSource.volume = _tensionTarget * musicVolume * newMix;
            newCombatSource.volume = _combatTarget * musicVolume * newMix;

            yield return null;
        }

        oldBase.Stop();
        oldTension.Stop();
        oldCombat.Stop();

        oldBase.volume = 0f;
        oldTension.volume = 0f;
        oldCombat.volume = 0f;

        _usingSetA = !_usingSetA;
        _musicFadeCoroutine = null;
    }

    public void SetCalmMix()
    {
        Debug.Log("Setting calm mix");
        _baseTarget = 1f;
        _tensionTarget = 0f;
        _combatTarget = 0f;
    }

    public void SetTensionMix()
    {
        Debug.Log("Setting tension mix");
        _baseTarget = 0.2f;
        _tensionTarget = 1f;
        _combatTarget = 0f;
    }

    public void SetCombatMix()
    {
        Debug.Log("Setting combat mix");
        _baseTarget = 0.2f;
        _tensionTarget = 0.7f;
        _combatTarget = 1f;
    }

    public void RefreshVolumes()
    {
        if (_soundSetting == null)
            return;

        _ambientSource.volume = _soundSetting.GetAmbientWindSoundVolumeNormalized();
    }

    private AudioSource GetActiveBaseSource() => _usingSetA ? _baseSourceA : _baseSourceB;
    private AudioSource GetActiveTensionSource() => _usingSetA ? _tensionSourceA : _tensionSourceB;
    private AudioSource GetActiveCombatSource() => _usingSetA ? _combatSourceA : _combatSourceB;

    private AudioSource GetInactiveBaseSource() => _usingSetA ? _baseSourceB : _baseSourceA;
    private AudioSource GetInactiveTensionSource() => _usingSetA ? _tensionSourceB : _tensionSourceA;
    private AudioSource GetInactiveCombatSource() => _usingSetA ? _combatSourceB : _combatSourceA;
}