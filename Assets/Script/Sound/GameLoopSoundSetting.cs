using UnityEngine;

public class GameLoopSoundSetting : MonoBehaviour
{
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
}