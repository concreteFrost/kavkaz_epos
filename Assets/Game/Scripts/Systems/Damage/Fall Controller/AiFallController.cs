using UnityEngine;

public class AiFallController : BaseFallController
{

    IRagdollController ragdollController;
    private bool fallDamageCalculated;

    public void Init(IRagdollController ragdollController, IDamagable damagable, Transform self, CharacterAudioManager audioManager)
    {
        this.ragdollController = ragdollController;
        this.damagable = damagable;
        this.self = self;
        this.audioManager = audioManager;
        wasLastGroundedPositionRegistered = false;
        fallDamageCalculated = false;
    }

    private void Update()
    {
        TrackFall();
    }

    protected override void TrackFall()
    {
        if (damagable == null) return;
        if (damagable.IsDead) return;

        if (!ragdollController.IsKnockedOut)
        {
            wasLastGroundedPositionRegistered = false;
            fallDamageCalculated = false;
            return;
        }

        if (!wasLastGroundedPositionRegistered)
        {
            wasLastGroundedPositionRegistered = true;
            lastGroundedPosition = self.position;

        }
        else if (!fallDamageCalculated && !ragdollController.IsBonesMoving())
        {

            // До завершения нокаута приземление обрабатывается только один раз.
            fallDamageCalculated = true;
            CalculateFallDamage();
        }
    }


}
