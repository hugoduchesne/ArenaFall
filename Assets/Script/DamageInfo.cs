using UnityEngine;

public struct DamageInfo
{
    public int damage;
    public Vector3 hitPoint;
    public GameObject attacker;

    public static DamageInfo NewDamageInfo(int damage, Vector3 hitPoint, GameObject attacker)
    {
        DamageInfo damageInfo = new DamageInfo
        {
            damage = damage,
            hitPoint = hitPoint,
            attacker = attacker,
        };
        
        return damageInfo;
    }
}