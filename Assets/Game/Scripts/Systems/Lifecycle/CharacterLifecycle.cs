using System;
using UnityEngine;

public abstract class CharacterLifecycle : MonoBehaviour , ICharacterLifeCycle
{

    protected BaseDamageController damagable;
    protected CharacterStatsController statsController;
    protected CharacterStatsModifier statsModifier;
    protected CharacterAudioManager audioManager;
    public Vector3 respawnPosition;
    protected Transform self;

    public Action<bool> AliveStateChanged { get; internal set; }

    public abstract void Die();
    public abstract void Respawn(Vector3 pos);

    public void NotifyAlive(bool isAlive)
    {
        AliveStateChanged?.Invoke(isAlive);
    }

    protected void BaseInit(CharacterStatsController statsController, CharacterStatsModifier statsModifier,CharacterAudioManager audioManager ,BaseDamageController damageController, Vector3 startingPostion, Transform self)
    {
        UnsubscribeHealth();
        this.statsModifier = statsModifier;
        this.statsController = statsController;
        this.audioManager = audioManager;
        this.damagable = damageController;
        this.respawnPosition = startingPostion;
        this.self = self;

        if (isActiveAndEnabled)
            statsController.Health.Depleted += Die;
    }

    protected virtual void OnEnable()
    {
        if (statsController != null)
            statsController.Health.Depleted += Die;
    }

    protected virtual void OnDisable() => UnsubscribeHealth();

    private void UnsubscribeHealth()
    {
        if (statsController != null)
            statsController.Health.Depleted -= Die;
    }
    
    public void SetStartingPosition(Vector3 pos)
    {
        respawnPosition = pos;
    }

    public void ResetPosition()
    {
        self.position = respawnPosition;
    }

}
