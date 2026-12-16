using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Serialization;
using FMODUnity;

public enum AttackOrigin
{
    left = 0,
    right = 1,
    ground = 2,
}

[System.Serializable]
public class WeaponAttack
{
    public DamageData damageData;

    [Header("Дистанция запуска ИИ")]
    [Min(0f)]
    [Tooltip("Минимальная дистанция начала атаки. Для обычной серии рекомендуется ноль; для прыжка позволяет запретить запуск вплотную.")]
    public float minAttackDistance;

    [FormerlySerializedAs("minDistance")]
    [Min(0f)]
    [Tooltip("Максимальная дистанция начала атаки. Для комбо ИИ проверяется перед каждым ударом; если цель вне диапазона, серия завершается.")]
    public float maxAttackDistance = 1.3f;

    /// <summary>Проверяет расстояние до цели перед запуском атаки ИИ.</summary>
    public bool IsInRange(float distance) =>
        maxAttackDistance > 0f &&
        distance >= minAttackDistance && distance <= maxAttackDistance;

    public float staminaPenalty = 1f;

    [FormerlySerializedAs("fromHand")]
    [Tooltip("Область попадания: левая рука, правая рука или сфера у основания персонажа.")]
    public AttackOrigin attackOrigin = AttackOrigin.right;

    public AnimationInfoSO animationInfo;

    [Tooltip("Необязательный звук атаки вместо стандартного. Время запуска задаётся в Animation Info → Audio Start Time.")]
    public EventReference overrideAudioEvent;

    public float invincibleStartFrame = 0f;
    public float invincibleEndFrame = 0f;

    [Header("Доп визуальный эффект")]
    [Tooltip("Необязательный префаб частиц попадания. Запускается один раз на Hit Start Frame в точке Attack Origin и воспроизводится без зацикливания.")]
    public GameObject fxParticles;

}



[CreateAssetMenu(fileName = "AttackSet", menuName = ScriptablePaths.WEAPON_ATTACK_PATH + "/AttackSet")]
public class AttackSO : ScriptableObject
{
    public List<WeaponAttack> attackList;

    public WeaponAttack powerAttack;
}
