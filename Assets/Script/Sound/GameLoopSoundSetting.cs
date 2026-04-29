using UnityEngine;

public class GameLoopSoundSetting : MonoBehaviour
{
    private const string PrefKeyFireBallStart = "sound_fireball_start";
    private const string PrefKeyFireBallImpact = "sound_fireball_impact";
    private const string PrefKeySwordAttack   = "sound_sword";
    private const string PrefKeyEnemyAttack   = "sound_enemy";
    private const string PrefKeyPlayerRunning = "sound_run";
    private const string PrefKeyAmbientWind   = "sound_ambient_wind";
    private const string PrefKeyAmbientLava   = "sound_ambient_lava";
    private const string PrefKeyMusic         = "sound_music";
    private const string PrefKeyJingles       = "sound_jingles";

    public static string KeyFireBallStart => "sound_fireball_start";
    public static string KeyFireBallImpact => "sound_fireball_impact";
    public static string KeySwordAttack    => "sound_sword";
    public static string KeyEnemyAttack    => "sound_enemy";
    public static string KeyPlayerRunning  => "sound_run";
    public static string KeyAmbientWind    => "sound_ambient_wind";
    public static string KeyAmbientLava    => "sound_ambient_lava";
    public static string KeyMusic          => "sound_music";
    public static string KeyJingles        => "sound_jingles";


    [Header("Fireball")]
    [Range(0, 100)][SerializeField] private int fireBallStartVolume = 100;
    [Range(0, 100)][SerializeField] private int fireBallImpactVolume = 100;

    [Header("Combat")]
    [Range(0, 100)][SerializeField] private int swordAttackVolume = 100;
    [Range(0, 100)][SerializeField] private int enemyAttackVolume = 100;
    
    [Header("Player Mouvement")]
    [Range(0, 100)][SerializeField] private int playerRunningVolume = 100;
    
    [Header("Environement")]
    [Range(0, 100)][SerializeField] private int ambientWindSoundVolume = 100;
    [Range(0, 100)][SerializeField] private int ambientLavaSoundVolume = 100;

    [Header("Music")]
    [Range(0, 100)][SerializeField] private int roundMusicVolume = 100;
    
    [Header("Jingles")]
    [Range(0, 100)][SerializeField] private int jinglesVolume = 100;

    public void SetFireBallStartVolume(int value)
    {
        fireBallStartVolume = Mathf.Clamp(value, 0, 100);
    }

    public float GetFireBallStartVolumeNormalized()
    {
        return fireBallStartVolume / 100f;
    }

    public void SetFireBallImpactVolume(int value)
    {
        fireBallImpactVolume = Mathf.Clamp(value, 0, 100);
    }

    public float GetFireBallImpactVolumeNormalized()
    {
        return fireBallImpactVolume / 100f;
    }

    public void SetSwordAttackVolume(int value)
    {
        swordAttackVolume = Mathf.Clamp(value, 0, 100);
    }

    public float GetSwordAttackVolumeNormalized()
    {
        return swordAttackVolume / 100f;
    }

    public void SetEnemyAttackVolume(int value)
    {
        enemyAttackVolume = Mathf.Clamp(value, 0, 100);
    }

    public float GetEnemyAttackVolumeNormalized()
    {
        return enemyAttackVolume / 100f;
    }
    
    
    public void SetPlayerRunningVolume(int value)
    {
        playerRunningVolume = Mathf.Clamp(value, 0, 100);
    }

    public float GetPlayerRunningVolumeNormalized()
    {
        return playerRunningVolume / 100f;
    }


    public void SetAmbientWindSoundVolume(int value)
    {
        ambientWindSoundVolume = Mathf.Clamp(value, 0, 100);
    }

    public float GetAmbientWindSoundVolumeNormalized()
    {
        return ambientWindSoundVolume * 0.5f / 100f;
    }

    public void SetMusicVolume(int value)
    {
        roundMusicVolume = Mathf.Clamp(value, 0, 100);
    }
    
    public float GetMusicVolumeNormalized()
    {
        return roundMusicVolume * 0.5f / 100f;
    }
    
    
    public void SetAmbientLavaSoundVolume(int value)
    {
        ambientLavaSoundVolume = Mathf.Clamp(value, 0, 100);
    }

    public float GetAmbientLavaSoundVolumeNormalized()
    {
        return ambientLavaSoundVolume / 100f;
    }

    public void SetJingleVolume(int value)
    {
        jinglesVolume = Mathf.Clamp(value, 0, 100);
    }

    public float GetJinglesVolumeNormalized()
    {
        return jinglesVolume / 100f;
    }

    private void Awake() => LoadFromPrefs();

    public void SaveToPrefs()
    {
        PlayerPrefs.SetInt(PrefKeyFireBallStart, fireBallStartVolume);
        PlayerPrefs.SetInt(PrefKeyFireBallImpact, fireBallImpactVolume);
        PlayerPrefs.SetInt(PrefKeySwordAttack,    swordAttackVolume);
        PlayerPrefs.SetInt(PrefKeyEnemyAttack,    enemyAttackVolume);
        PlayerPrefs.SetInt(PrefKeyPlayerRunning,  playerRunningVolume);
        PlayerPrefs.SetInt(PrefKeyAmbientWind,    ambientWindSoundVolume);
        PlayerPrefs.SetInt(PrefKeyAmbientLava,    ambientLavaSoundVolume);
        PlayerPrefs.SetInt(PrefKeyMusic,          roundMusicVolume);
        PlayerPrefs.SetInt(PrefKeyJingles,        jinglesVolume);
        PlayerPrefs.Save();
    }

    public void LoadFromPrefs()
    {
        fireBallStartVolume    = PlayerPrefs.GetInt(PrefKeyFireBallStart, 100);
        fireBallImpactVolume   = PlayerPrefs.GetInt(PrefKeyFireBallImpact, 100);
        swordAttackVolume      = PlayerPrefs.GetInt(PrefKeySwordAttack,    100);
        enemyAttackVolume      = PlayerPrefs.GetInt(PrefKeyEnemyAttack,    100);
        playerRunningVolume    = PlayerPrefs.GetInt(PrefKeyPlayerRunning,  100);
        ambientWindSoundVolume = PlayerPrefs.GetInt(PrefKeyAmbientWind,    100);
        ambientLavaSoundVolume = PlayerPrefs.GetInt(PrefKeyAmbientLava,    100);
        roundMusicVolume       = PlayerPrefs.GetInt(PrefKeyMusic,          100);
        jinglesVolume          = PlayerPrefs.GetInt(PrefKeyJingles,        100);
    }
}