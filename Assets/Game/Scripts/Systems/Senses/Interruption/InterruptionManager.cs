using UnityEngine;

public class InterruptionManager : MonoBehaviour
{
    private EnemyPassiveInterruptionHandler passiveInterruptionHandler;
    private IDamagable damageController;
    private IPushable pushReceiver;
    private bool subscribed;

    public void Init(Transform self, IDamagable damageController, IPushable pushReceiver, IEnemyPerception fOVController)
    {
        Unsubscribe();
        this.damageController = damageController;
        this.pushReceiver = pushReceiver;
        passiveInterruptionHandler = new EnemyPassiveInterruptionHandler();
        passiveInterruptionHandler.Init(self, fOVController, damageController);
        if (isActiveAndEnabled) Subscribe();
    }

    private void OnEnable() => Subscribe();
    private void OnDisable() => Unsubscribe();

    private void Subscribe()
    {
        if (subscribed || passiveInterruptionHandler == null || damageController == null) return;
        damageController.DamageTaken += passiveInterruptionHandler.OnDamageTaken;
        if (pushReceiver != null)
            pushReceiver.PushReceived += passiveInterruptionHandler.OnDamageTaken;
        subscribed = true;
    }

    private void Unsubscribe()
    {
        if (!subscribed) return;
        damageController.DamageTaken -= passiveInterruptionHandler.OnDamageTaken;
        if (pushReceiver != null)
            pushReceiver.PushReceived -= passiveInterruptionHandler.OnDamageTaken;
        subscribed = false;
    }
}
