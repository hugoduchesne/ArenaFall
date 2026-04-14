using UnityEngine;

public class MenuMusicSetting : MonoBehaviour
{
    [Header("Music")]
    [Range(0, 100)][SerializeField] private int musicVolume = 100;
    
    [Range(0, 100)][SerializeField] private int clickVolume = 100;
    
    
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
}
