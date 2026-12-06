using UnityEngine;

public class EnemyNotifierManager : MonoBehaviour, IEnemyNotifier
{
    [SerializeField] NotifierDataSO notifierDataSO;
    private float eventListenDistance;

    EnemyNotifierListener listener;
    EnemyNotifier notifier;

  

    public void Init(Transform self,EnemyFOVController fov, IDamagable damageController)
    {
        Unsubscribe();
        notifier = new EnemyNotifier();
        SetEventListenDistance(notifierDataSO);

        listener = new EnemyNotifierListener(self,damageController, fov, eventListenDistance);
        if (isActiveAndEnabled)
            Subscribe();

    }

    private void OnEnable() => Subscribe();
    private void OnDisable() => Unsubscribe();

    private void Subscribe()
    {
        if (listener != null)
            EnemyNotifier.NotifyAboutTarget += listener.OnNotify;
    }

    private void Unsubscribe()
    {
        if (listener != null)
            EnemyNotifier.NotifyAboutTarget -= listener.OnNotify;
    }

    private void SetEventListenDistance(NotifierDataSO notifierDataSO)
    {
        if (notifierDataSO == null)
        {
            Debug.Log("no notifier data found, event listend distance is set to 20f");
            eventListenDistance = 20f;
        }
        else
        {
            eventListenDistance = notifierDataSO.eventListenDistance;
        }
    }

    public void Notify(IDamagable dm)
    {
        notifier.Notify(dm);
    }
}
