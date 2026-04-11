using UnityEngine;

/// Plays UI sound effects. This component must be on the same GameObject as UIManager (DontDestroyOnLoad). Assign audio clips in Inspector.
[RequireComponent(typeof(AudioSource))]
public class UISoundPlayer : MonoBehaviour
{
    public static UISoundPlayer Instance { get; private set; }

    [Header("Panel SFX")]
    [SerializeField] private AudioClip panelOpenClip;
    [SerializeField] private AudioClip panelCloseClip;

    [Header("Button SFX")]
    [SerializeField] private AudioClip buttonHoverClip;
    [SerializeField] private AudioClip buttonClickClip;

    [Header("Game Event SFX")]
    [SerializeField] private AudioClip victoryStingClip;
    [SerializeField] private AudioClip defeatStingClip;
    [SerializeField] private AudioClip waveAnnouncementClip;

    [Header("Volume")]
    [SerializeField] [Range(0f, 1f)] private float sfxVolume = 0.8f;
    [SerializeField] [Range(0f, 1f)] private float hoverVolume = 0.35f;

    private AudioSource _source;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(this);
            return;
        }
        Instance = this;

        _source = GetComponent<AudioSource>();
        _source.playOnAwake = false;
        _source.spatialBlend = 0f; // 2D audio for UI
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    // Public API.

    public void PlayPanelOpen()  => Play(panelOpenClip, sfxVolume);
    public void PlayPanelClose() => Play(panelCloseClip, sfxVolume);
    public void PlayHover()      => Play(buttonHoverClip, hoverVolume);
    public void PlayClick()      => Play(buttonClickClip, sfxVolume);

    public void PlayGameOver(bool victory) =>
        Play(victory ? victoryStingClip : defeatStingClip, sfxVolume);

    public void PlayWaveAnnouncement() => Play(waveAnnouncementClip, sfxVolume);

    // Implementation.

    /// Plays sound using PlayOneShot to allow simultaneous audio (e.g. quick hover over multiple buttons during stagger).
    private void Play(AudioClip clip, float volume)
    {
        if (clip == null || volume <= 0f || _source == null) return;
        _source.PlayOneShot(clip, volume);
    }
}
