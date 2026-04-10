using UnityEngine;

[RequireComponent(typeof(MenuMusicSetting))]
public class MenuMusic : MonoBehaviour
{
    [Header("Menu music")]
    [SerializeField] private AudioClip menuMusicClip;
    
    [Header("Menu On Click")]
    [SerializeField] private AudioClip clickClip;
    
    private AudioListener menuAudioListener;

    private AudioSource _musicSource;
    private AudioSource _clickSource;
    private MenuMusicSetting _menuSetting;

    public static MenuMusic Instance;
    

    private void Awake()
    {
        
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        DontDestroyOnLoad(gameObject);
        
        _menuSetting = GetComponent<MenuMusicSetting>();
        _musicSource = gameObject.AddComponent<AudioSource>();
        _clickSource = gameObject.AddComponent<AudioSource>();
        _musicSource.playOnAwake = false;
    }
    
    private AudioListener GetCurrentListener()
    {
        var cam = Camera.main;
        return cam != null ? cam.GetComponent<AudioListener>() : null;
    }
    
    private void EnableListener(bool listenerEnabled)
    {
        var listener = GetCurrentListener();
        if (listener != null) listener.enabled = listenerEnabled;
    }


    private void Start()
    {
        StartMenuMusic();
    }

    public void StartMenuMusic()
    {
        if (menuMusicClip == null) return;
        
        EnableListener(true);
        _musicSource.clip = menuMusicClip;
        _musicSource.volume = _menuSetting.getMusicVolume();
        _musicSource.loop = true;
        _musicSource.Play();
    }

    // PAS OUBLIER DE APPELER AUSSI DANS UI
    public void ApplyMusicVolume()
    {
        _musicSource.volume = _menuSetting.getMusicVolume();
    }

    
    public void StopMenuMusic()
    {
        if (_musicSource.isPlaying)
        {
            _musicSource.loop = false;
            _musicSource.Stop();
        }

        if (_clickSource.isPlaying)
        {
            _clickSource.Stop();
        }
        EnableListener(false);
        
    }
    
    public void PlayClick()
    {
        if (clickClip == null || _clickSource == null || _menuSetting== null) return;
        _clickSource.PlayOneShot(clickClip, _menuSetting.getClickVolume());
    }
}