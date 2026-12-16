using UnityEngine;

[System.Serializable]
public class EnemyChaseHandler
{

    CharacterBehaviourStatsSO stats;

    [SerializeField] private float lostTargetTimer;

    public EnemyChaseHandler(CharacterBehaviourStatsSO stats)
    {
        this.stats = stats;
    }

    #region Target Chase State
    public void ResetChaseState()
    {
        lostTargetTimer = 0f;
    }

    public void UpdateLostTargetTimer(bool isVisible) => lostTargetTimer = isVisible ? 0f : lostTargetTimer + Time.deltaTime;

    public bool HasLostTargetTimerExceeded() => lostTargetTimer > stats.maxLostTargetTimer;

    public bool IsTargetFar(float dist) => dist >= stats.maxChaseDistance;

    public bool IsCloseToAttack(float dist) => dist <= stats.fromChaseToCombatDistance;

    #endregion
}
