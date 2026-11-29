using UnityEngine;

public class AiFallController : BaseFallController
{

    IRagdollController ragdollController;

    public void Init(IRagdollController ragdollController, IDamagable damagable, Transform self, CharacterAudioManager audioManager)
    {
        this.ragdollController = ragdollController;
        this.damagable = damagable;
        this.self = self;
        this.audioManager = audioManager;
    }

    private void Update()
    {
        TrackFall();
    }

    protected override void TrackFall()
    {
        if (damagable == null) return;
        if (damagable.IsDead) return;

        if (ragdollController.IsKnockedOut && !wasLastGroundedPositionRegistered)
        {
            wasLastGroundedPositionRegistered = true;
            lastGroundedPosition = self.position;

        }
        else if (!ragdollController.IsBonesMoving() && wasLastGroundedPositionRegistered)
        {

            wasLastGroundedPositionRegistered = false;
            CalculateFallDamage();
        }
    }


}
