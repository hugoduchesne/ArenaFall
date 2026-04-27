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

    [Header("Jingle Clip")]
    [SerializeField] private AudioClip StartingRound1Clip;
    [SerializeField] private AudioClip StartingRound2Clip;
    [SerializeField] private AudioClip StartingRound3Clip;
    [SerializeField] private AudioClip YouWinClip;
    [SerializeField] private AudioClip YouLoseClip;

    [Header("Jingle Settings")]
    [SerializeField] private bool stopPreviousJingle = true;

    [Header("Music Ducking (during jingles)")]
    [Tooltip("Facteur appliqué à la musique pendant un jingle. 0.3 = 30%.")]
    [SerializeField, Range(0f, 1f)] private float musicDuckedFactor = 0.3f;

    [Tooltip("Temps (secondes) pour descendre la musique au volume ducké.")]
    [SerializeField] private float duckFadeDownDuration = 0.15f;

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
    private AudioSource _jingleSource;

    private bool _usingSetA = true;
    private Coroutine _musicFadeCoroutine;
    
    private float _musicDucking = 1f;
    private Coroutine _duckDownCoroutine;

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
        _jingleSource = gameObject.AddComponent<AudioSource>();

        SetupMusicSource(_baseSourceA);
        SetupMusicSource(_tensionSourceA);
        SetupMusicSource(_combatSourceA);

        SetupMusicSource(_baseSourceB);
        SetupMusicSource(_tensionSourceB);
        SetupMusicSource(_combatSourceB);

        SetupAmbientSource();
        SetupJingleSource(_jingleSource);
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

        float baseTargetVol = _baseTarget * masterMusicVolume * _musicDucking;
        float tensionTargetVol = _tensionTarget * masterMusicVolume * _musicDucking;
        float combatTargetVol = _combatTarget * masterMusicVolume * _musicDucking;

        activeBase.volume = Mathf.MoveTowards(activeBase.volume, baseTargetVol, channelLerpSpeed * Time.deltaTime);
        activeTension.volume = Mathf.MoveTowards(activeTension.volume, tensionTargetVol, channelLerpSpeed * Time.deltaTime);
        activeCombat.volume = Mathf.MoveTowards(activeCombat.volume, combatTargetVol, channelLerpSpeed * Time.deltaTime);
        
        _ambientSource.volume = _soundSetting.GetAmbientWindSoundVolumeNormalized();
        
        _jingleSource.volume = 1f;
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

    private void SetupJingleSource(AudioSource source)
    {
        source.playOnAwake = false;
        source.loop = false;
        source.spatialBlend = 0f;
        source.volume = _soundSetting.GetJinglesVolumeNormalized();
    }

    public void HandleAmbientSound()
    {
        if (ambientClip == null || _soundSetting == null)
            return;

        _ambientSource.clip = ambientClip;
        _ambientSource.volume = _soundSetting.GetAmbientWindSoundVolumeNormalized();

        if (!_ambientSource.isPlaying)
            _ambientSource.Play();
    }

    
    private void DuckMusicAndKeep()
    {
        if (_duckDownCoroutine != null)
            StopCoroutine(_duckDownCoroutine);

        _duckDownCoroutine = StartCoroutine(FadeDuckingDownAndKeep());
    }

    private IEnumerator FadeDuckingDownAndKeep()
    {
        float from = _musicDucking;
        float to = musicDuckedFactor;

        if (duckFadeDownDuration <= 0f)
        {
            _musicDucking = to;
            _duckDownCoroutine = null;
            yield break;
        }

        float t = 0f;
        while (t < duckFadeDownDuration)
        {
            t += Time.deltaTime;
            float k = Mathf.Clamp01(t / duckFadeDownDuration);
            _musicDucking = Mathf.Lerp(from, to, k);
            yield return null;
        }

        _musicDucking = to;
        _duckDownCoroutine = null;
    }
    
    public void PlayRoundStartJingle(int round)
    {
        if (_soundSetting == null) return;

        AudioClip clip = null;
        switch (round)
        {
            case 1: clip = StartingRound1Clip; break;
            case 2: clip = StartingRound2Clip; break;
            case 3: clip = StartingRound3Clip; break;
        }

        PlayJingleInternal(clip);
    }

    public void PlayYouWinJingle() => PlayJingleInternal(YouWinClip);
    public void PlayYouLoseJingle() => PlayJingleInternal(YouLoseClip);

    private void PlayJingleInternal(AudioClip clip)
    {
        if (_soundSetting == null) return;
        if (clip == null) return;

        if (stopPreviousJingle && _jingleSource.isPlaying)
            _jingleSource.Stop();
        
        DuckMusicAndKeep();

        float vol = _soundSetting.GetJinglesVolumeNormalized();
        _jingleSource.PlayOneShot(clip, vol);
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
            StopCoroutine(_musicFadeCoroutine);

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

            float duck = _musicDucking;

            oldBase.volume = _baseTarget * musicVolume * oldMix * duck;
            oldTension.volume = _tensionTarget * musicVolume * oldMix * duck;
            oldCombat.volume = _combatTarget * musicVolume * oldMix * duck;

            newBaseSource.volume = _baseTarget * musicVolume * newMix * duck;
            newTensionSource.volume = _tensionTarget * musicVolume * newMix * duck;
            newCombatSource.volume = _combatTarget * musicVolume * newMix * duck;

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
        _baseTarget = 1f;
        _tensionTarget = 0f;
        _combatTarget = 0f;
    }

    public void SetTensionMix()
    {
        _baseTarget = 0.2f;
        _tensionTarget = 1f;
        _combatTarget = 0f;
    }

    public void SetCombatMix()
    {
        _baseTarget = 0.2f;
        _tensionTarget = 0.7f;
        _combatTarget = 1f;
    }

    private void StopCoroutines()
    {
        if (_musicFadeCoroutine != null)
        {
            StopCoroutine(_musicFadeCoroutine);
            _musicFadeCoroutine = null;
        }
        if (_duckDownCoroutine != null)
        {
            StopCoroutine(_duckDownCoroutine);
            _duckDownCoroutine = null;
        }
    }
    
    public void PauseAllSounds()
    {
        // Stoppe les coroutines (sinon les volumes/crossfades continuent à changer)
        StopCoroutines();

        // Pause toutes les sources
        PauseSource(_baseSourceA);
        PauseSource(_tensionSourceA);
        PauseSource(_combatSourceA);

        PauseSource(_baseSourceB);
        PauseSource(_tensionSourceB);
        PauseSource(_combatSourceB);

        PauseSource(_ambientSource);
        PauseSource(_jingleSource);
    }
    
    public void ResumeAllSounds()
    {
        // Reprend les sources
        UnPauseSource(_baseSourceA);
        UnPauseSource(_tensionSourceA);
        UnPauseSource(_combatSourceA);

        UnPauseSource(_baseSourceB);
        UnPauseSource(_tensionSourceB);
        UnPauseSource(_combatSourceB);

        UnPauseSource(_ambientSource);
        UnPauseSource(_jingleSource);
        
        _musicDucking = 1f;
    }

    public void PauseAmbientAndJingle()
    {
        StopCoroutines();
        PauseSource(_ambientSource);
        PauseSource(_jingleSource);
    }

    public void PauseAmbient()
    {
        StopCoroutines();
        PauseSource(_ambientSource);
    }

    public void ResumeAmbientAndJingle()
    {
        UnPauseSource(_ambientSource);
        UnPauseSource(_jingleSource);
        _musicDucking = 1f;
    }
    
    public void StopAllSound()
    {
        StopCoroutines();
        
        StopSource(_baseSourceA);
        StopSource(_tensionSourceA);
        StopSource(_combatSourceA);

        StopSource(_baseSourceB);
        StopSource(_tensionSourceB);
        StopSource(_combatSourceB);

        StopSource(_ambientSource);
        StopSource(_jingleSource);
        
    }
    
    public void StopAllExceptJingle()
    {
        StopCoroutines();
    
        StopSource(_baseSourceA);
        StopSource(_tensionSourceA);
        StopSource(_combatSourceA);

        StopSource(_baseSourceB);
        StopSource(_tensionSourceB);
        StopSource(_combatSourceB);

        StopSource(_ambientSource);
        
    }

    private static void PauseSource(AudioSource s)
    {
        if (s != null && s.isPlaying)
            s.Pause();
    }

    private static void UnPauseSource(AudioSource s)
    {
        if (s != null)
            s.UnPause();
    }

    private static void StopSource(AudioSource s)
    {
        if (s != null)
            s.Stop();
    }
    

    private AudioSource GetActiveBaseSource() => _usingSetA ? _baseSourceA : _baseSourceB;
    private AudioSource GetActiveTensionSource() => _usingSetA ? _tensionSourceA : _tensionSourceB;
    private AudioSource GetActiveCombatSource() => _usingSetA ? _combatSourceA : _combatSourceB;

    private AudioSource GetInactiveBaseSource() => _usingSetA ? _baseSourceB : _baseSourceA;
    private AudioSource GetInactiveTensionSource() => _usingSetA ? _tensionSourceB : _tensionSourceA;
    private AudioSource GetInactiveCombatSource() => _usingSetA ? _combatSourceB : _combatSourceA;
}