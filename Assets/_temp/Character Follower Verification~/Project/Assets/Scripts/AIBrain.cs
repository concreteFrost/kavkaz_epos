﻿using UnityEngine;

public enum AIStateResult
{
    None = 0,
    Idle = 1,
    Patrol = 2,
    Chase = 3,
    Attack = 4,
    Wait = 5,
    MoveToStartPosition = 6,
    Strafe = 7,
    //MoveToInterruptor = 8,
}

public abstract class AIBrain : MonoBehaviour, IBrain
{
    public abstract void ForceStop();
    public abstract void SetPaused(bool paused);
    public abstract void SetInitialState();

    public abstract void ForceChangeState(IAIState state);

    protected PlayerServiceLocator playerLocator;

    public bool isActivated = false;

    public void SetActivated(bool activated)
    {

        isActivated = activated;

        if (isActivated) SetInitialState();
    }

    protected void TrackActivation(Vector3 selfPosition)
    {
        if (playerLocator == null && GameRunner.Instance != null && GameRunner.Instance.Player != null)
        {
            playerLocator = GameRunner.Instance.Player.serviceLocator;
        }

        if (playerLocator != null)
        {

            // pl = playerLocator.transform;

            float dist = Vector3.Distance(selfPosition, playerLocator.transform.position);

            if (dist < 30f)
            {
                SetActivated(true);

            }

        }
    }

}