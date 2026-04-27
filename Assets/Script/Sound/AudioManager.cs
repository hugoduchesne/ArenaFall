using UnityEngine;

public class AudioManager : MonoBehaviour
{
    
    public static AudioManager Instance { get; private set; }
    private GameLoopSound _gameLoopSound;
    
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void EnsureExists()
    {
        if (Instance != null) return;

        var existing = FindFirstObjectByType<AudioManager>();
        if (existing != null)
        {
            Instance = existing;
            DontDestroyOnLoad(existing.gameObject);
            return;
        }

        var go = new GameObject("AudioManager");
        Instance = go.AddComponent<AudioManager>();
        DontDestroyOnLoad(go);
    }
    
    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);
    }
    
    
    private GameLoopSound GetGameLoopSound()
    {
        if (_gameLoopSound == null)
            _gameLoopSound = FindFirstObjectByType<GameLoopSound>();
        return _gameLoopSound;
    }

    public void PauseAllAmbientSounds()
    {
        var gls = GetGameLoopSound();
        if(gls != null) gls.PauseAmbient();
        var ambients = FindObjectsByType<AmbientZoneSound>(FindObjectsSortMode.None);
        foreach (var a in ambients)
            a.PauseSound();
    }
    
    
    public void PauseAllAmbientAndJingleSounds()
    {
        var gls = GetGameLoopSound();
        if(gls != null) gls.PauseAmbientAndJingle();
        var ambients = FindObjectsByType<AmbientZoneSound>(FindObjectsSortMode.None);
        foreach (var a in ambients)
            a.PauseSound();
    }

    public void ResumeAllAmbientSounds()
    {
        var gls = GetGameLoopSound();
        if(gls != null) gls.ResumeAmbientAndJingle();
        var ambients = FindObjectsByType<AmbientZoneSound>(FindObjectsSortMode.None);
        foreach (var a in ambients)
            a.ResumeSound();
    }


    public void PauseAllSounds()
    {
        var gls = GetGameLoopSound();
        if(gls != null) gls.PauseAllSounds();
        var ambients = FindObjectsByType<AmbientZoneSound>(FindObjectsSortMode.None);
        foreach (var a in ambients)
            a.PauseSound();
    }

    public void ResumeAllSounds()
    {
        var gls = GetGameLoopSound();
        if(gls != null) gls.ResumeAllSounds();
        var ambients = FindObjectsByType<AmbientZoneSound>(FindObjectsSortMode.None);
        foreach (var a in ambients)
            a.ResumeSound();
    }


    public void StopAllSoundsExceptJingle()
    {
        var gls = GetGameLoopSound();
        if(gls != null) gls.StopAllExceptJingle();
        var ambients = FindObjectsByType<AmbientZoneSound>(FindObjectsSortMode.None);
        foreach (var a in ambients)
            a.StopSound();
    }
}
