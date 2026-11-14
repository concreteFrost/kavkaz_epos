using System;
using UnityEngine;

public class PlayerLifecycle : CharacterLifecycle
{

    public Action PlayerDied;
    public Action Respawned;
    PlayerFallController fallController;
    
    public void Init(
    BaseHumanoidDamageController damagable, CharacterStatsController statsController, CharacterStatsModifier statsModifier,CharacterAudioManager audioManager ,Vector3 startingPosition, Transform self, PlayerFallController fallController)
    {
        BaseInit(statsController, statsModifier,audioManager ,damagable, startingPosition, self);
        this.fallController = fallController;   
   
    }

    public override void Die()
    {
        if (damagable.IsDead) return;

        damagable.IsDead = true;

        PlayerDied?.Invoke();

        if (GameRunner.Instance == null) return;

        var currentSceneName = GameRunner.Instance.activeLevel.GetLevelName();
        SceneTransitionManager.Instance.TravelToLevel(currentSceneName, respawnPosition);


    }

    public override void Respawn(Vector3 pos)
    {
        damagable.IsDead = false;

        statsModifier.ClearAllStats();
        statsController.ResetAllStats();
        fallController.ResetLastGroundedPosition(pos); 

        SetStartingPosition(pos);
        ResetPosition();
        // Передаём позицию спавна физике при включённой интерполяции Rigidbody.
        Physics.SyncTransforms();

        Respawned?.Invoke();
       

    }



}
