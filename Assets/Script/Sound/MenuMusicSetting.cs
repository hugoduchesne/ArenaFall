using UnityEngine;

public class MenuMusicSetting : MonoBehaviour
{
    private const string PrefKeyMusic = "sound_menu_music";
    private const string PrefKeyClick = "sound_menu_click";

    public static string KeyMusic => "sound_menu_music";
    public static string KeyClick => "sound_menu_click";

    [Header("Music")]
    [Range(0, 100)][SerializeField] private int musicVolume = 100;

    [Range(0, 100)][SerializeField] private int clickVolume = 100;

    private void Awake() => LoadFromPrefs();

    public void setMusicVolume(int value)
    {
        musicVolume = Mathf.Clamp(value, 0, 100);
    }

    public float getMusicVolume()
    {
        return musicVolume /  100f;
    }

    public void setClickVolume(int value)
    {
        clickVolume = Mathf.Clamp(value, 0, 100);
    }

    public float getClickVolume()
    {
        return clickVolume /  100f;
    }

    public void SaveToPrefs()
    {
        PlayerPrefs.SetInt(PrefKeyMusic, musicVolume);
        PlayerPrefs.SetInt(PrefKeyClick, clickVolume);
        PlayerPrefs.Save();
    }

    public void LoadFromPrefs()
    {
        musicVolume = PlayerPrefs.GetInt(PrefKeyMusic, 100);
        clickVolume = PlayerPrefs.GetInt(PrefKeyClick, 100);
    }
}
