using UnityEngine;

/// <summary>Зависимости состояний, общих для людей и животных.</summary>
public abstract class EnemyStateContext
{
    public Vector3 permamentPosition;
    public Vector3 permamentForward;
    public Transform self;
    public AgentController agentController;
    public EnemyFOVController fov;
    public IDamagable damageController;
    public EnemyStateTracker stateTracker;
    public EnemyNotifierManager notifierManager;
    public CharacterAudioManager audioManager;

    public abstract IAIMovement Motor { get; }
}
