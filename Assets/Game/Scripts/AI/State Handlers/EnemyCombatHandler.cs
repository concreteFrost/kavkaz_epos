using System.Collections;
using Unity.VisualScripting;
using UnityEngine;

public enum CombatMode
{
    Melee = 0,
    Magic = 1
}
public enum CombatTransition
{
    Attack = 0,
    Strafe = 1,
    FindWeapon = 2,
    Dodge = 3
}

[System.Serializable]
public class EnemyCombatHandler
{
    CharacterBehaviourStatsSO stats;
    CharacterStatsController statsController;
    private readonly AggressionHandler aggression;

    [SerializeField] bool canAttack = true;
    private float attackCooldownUntil;

    public bool IsAttackCooldownActive => Time.time < attackCooldownUntil;

    //power attack
    [SerializeField] private float powerAttackChance;

    [Header("Учёт повреждений")]
    [SerializeField] private float lastDamageTime = -10f;
    //[SerializeField] private int damageCounter;


    [Header("Додж")]
    [SerializeField] private float currentDodgeChance;
    [SerializeField] private float dodgeCounterResetTimer = 10f;

    [Header("Стрейф")]
    [SerializeField] private float blockStrafeCooldown = 0f;
    [SerializeField] private float maxBlockStrafeTimer = 5f;
    private bool attackAfterStrafe;
    [SerializeField] private bool isStrafeBlocked = false;

    [Header("Бег")]
    public bool willDecideToRun = false;
    private float maxDecideRunTimer = 7f;
    private float minDecideRunTimer = 3.5f;

    [Header("Транзит состояний")]

    [SerializeField] private float currDecideRunTimer = 0f;
    [SerializeField] private float currMaxDecideRunTimer = 0f;

    [Header("Звуки голоса")]
    private float minVoiceCooldown = 3f;
    private float maxVoiceCooldown = 5f;

    private float voiceCooldown;

    public bool CanDoVoice =>
        Time.time >= voiceCooldown;

    [Header("Защита")]
    private bool willUseDefence;

    public bool WillUseDefence() => willUseDefence;

    public void StartVoiceCooldown()
    {
        voiceCooldown = Time.time + Random.Range(minVoiceCooldown, maxVoiceCooldown);
    }


    public EnemyCombatHandler(CharacterBehaviourStatsSO behaviourStats, CharacterStatsController statsController,
        AggressionHandler aggression = null)
    {
        this.stats = behaviourStats;
        this.statsController = statsController;

        this.aggression = aggression ?? new AggressionHandler(behaviourStats);

        powerAttackChance = behaviourStats.initialPoweAttackChance;
        currentDodgeChance = behaviourStats.initialDodgeChance;

    }

    public void ResetCombatState(bool resetStrafeDecision = false)
    {
        if (resetStrafeDecision) attackAfterStrafe = false;

        SetCanAttack(!IsAttackCooldownActive);
        currentDodgeChance = stats.initialDodgeChance;
        ResetDecideRunTimer();

        RollDefenceChance();

    }



    #region Combat

    public bool CanAttack() => canAttack;

    public void SetCanAttack(bool val) => canAttack = val;

    /// <summary>Выбирает длину обычной серии с включённой верхней границей.</summary>
    public int GetPunchesCount()
    {
        int min = Mathf.Clamp(stats.minPunchesCount, 1, 10);
        int max = Mathf.Clamp(stats.maxPunchesCount, min, 10);
        return Random.Range(min, max + 1);
    }

    /// <summary>Хранит срок перезарядки независимо от текущего состояния ИИ.</summary>
    public void StartAttackCooldown()
    {
        attackCooldownUntil = Time.time + aggression.GetCombatTempo().attackCooldown;
        SetCanAttack(false);
    }

    public void FinishAttackCooldown()
    {
        attackCooldownUntil = 0f;
        SetCanAttack(true);
    }



    //работает только для смешанных врагов
    public CombatMode DecideCombatMode(float distance)
    {
        // Близко → почти всегда ближний бой
        if (distance < 3f)
        {
            return CombatMode.Melee;
        }

        // Средняя дистанция → смешанное поведение
        if (distance < 5f)
        {
            return Random.value < 0.5f ? CombatMode.Melee : CombatMode.Magic;
        }

        // Далеко → почти всегда магия
        return CombatMode.Magic;
    }

    #endregion

    #region Power Attack
    public float GetPowerAttackChance() => powerAttackChance;

    public bool WillPowerAttack() => powerAttackChance > Random.value;

    public void IncreasePowerAttackChance() => powerAttackChance += stats.powerAttackChanceMultiplier;

    public void ResetPowerAttackChance() => powerAttackChance = stats.initialPoweAttackChance;

    #endregion

    #region Dodge
    public float GetDodgeChance() => currentDodgeChance;

    public void UpdateDodgeChance()
    {
        if (Time.time - lastDamageTime > dodgeCounterResetTimer)
        {
            currentDodgeChance = stats.initialDodgeChance;
            isStrafeBlocked = false;
        }
    }

    public void SetStrafeBlocked(bool blocked) => isStrafeBlocked = blocked;

    public void IncreaseDodgeChance() => currentDodgeChance += stats.dodgeChanceMultiplier;

    public void ResetDodgeChance() => currentDodgeChance = stats.initialDodgeChance;


    #endregion

    #region Distance to Target;
    public bool IsChaseDistance(float distance) => distance >= stats.maxDistanceInCombat;

    public float GetEmitAttackDistance() => stats.emitAttackRange;

    //public bool IsLockOnDistance(float distance) => distance <= stats.targetLockOnDistance;

    #endregion

    #region Damage Handler
    public void RegisterDamage()
    {
        lastDamageTime = Time.time;

        IncreaseDodgeChance();
        IncreasePowerAttackChance();

        SetCanAttack(true);
        SetStrafeBlocked(true);
    }

    public void OnDamageTaken(IAttackSource attackSource)
    {
        RegisterDamage();

    }
    #endregion

    #region Defence Handler
    // public void ToggleShield(bool willRaise, IWeaponSetter inventory, IHumanoidMeleeCombat combatController)
    // {
    //     if (inventory.ShieldWeapon == null && combatController.IsShieldRaised)
    //     {
    //         combatController.CancelBlock();
    //         return;

    //     }
    //     if (willRaise)
    //     {
    //         combatController.PerformBlock();
    //     }
    //     else
    //     {
    //         combatController.CancelBlock();
    //     }

    // }

    //чем меньше здоровья тем больше защита
    public void RollDefenceChance()
    {
        HealthModel h = statsController.Health;
        if (h.CurrentMax <= 0f)
        {
            willUseDefence = false;
            return;
        }

        float chance = 1f - Mathf.Clamp01(h.Current / h.CurrentMax);

        willUseDefence = Random.value < chance;
    }

    #endregion

    #region Block Strafe 
    public void UpdateBlockStrafeTimer()
    {
        if (!isStrafeBlocked) return;

        blockStrafeCooldown += Time.deltaTime;

        if (blockStrafeCooldown >= maxBlockStrafeTimer)
        {

            blockStrafeCooldown = 0;
            isStrafeBlocked = false;
        }
    }

    public bool IsStrafeBlocked() => isStrafeBlocked;

    #endregion


    #region Run Decisions

    public void UpdateDecideToRunTimer()
    {
        currDecideRunTimer += Time.deltaTime;

        if (currDecideRunTimer >= currMaxDecideRunTimer)
        {
            SetWillDecideToRun(true);
        }
    }

    public bool HasDecideTimerExceeded() => currDecideRunTimer >= currMaxDecideRunTimer;

    public void ResetDecideRunTimer()
    {
        currDecideRunTimer = 0f;
        currMaxDecideRunTimer = Random.Range(minDecideRunTimer, maxDecideRunTimer);
        willDecideToRun = false;
    }

    public void SetWillDecideToRun(bool willRun) => willDecideToRun = willRun;
    #endregion

    public CombatTransition GetNextDecision() => GetNextDecision(true, true);

    public CombatTransition GetNextDecision(bool canStrafe, bool canDodge)
    {
        if (attackAfterStrafe)
        {
            attackAfterStrafe = false;
            return CombatTransition.Attack;
        }

        if (canStrafe && !isStrafeBlocked && Random.value < aggression.GetCombatTempo().strafeChance)
        {
            attackAfterStrafe = true;
            return CombatTransition.Strafe;
        }

        return AttackOrDodge(canDodge);
    }

    private CombatTransition AttackOrDodge(bool canDodge)
    {
        if (canDodge && currentDodgeChance >= Random.value)
            return CombatTransition.Dodge;

        return CombatTransition.Attack;
    }


}
