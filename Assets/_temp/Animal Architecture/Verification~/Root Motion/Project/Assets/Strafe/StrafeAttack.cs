using System;
using UnityEngine;

public class StrafeAttack : MonoBehaviour, IAttackAnimationActions, IAnimationStats
{
    public WeaponAttack attack = new WeaponAttack();
    public WeaponAttack CurrentAttack => attack;
    public bool IsAttacking { get; set; }
    public bool ShouldPlayAttackAudio => true;
    public float PushStaminaPenalty => 1f;
    public int ended;
    public event Action OnAttackEnd;
    public void BeginHit() { }
    public void EndHit() { }
    public void PlayAttackSound() { }
    public void SpendStamina(float value) { }
    public void ForceAttackCancel() { IsAttacking = false; }
    public void EndAttack() { ended++; IsAttacking = false; OnAttackEnd?.Invoke(); }
}
