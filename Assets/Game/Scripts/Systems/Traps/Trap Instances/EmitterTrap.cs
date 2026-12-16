using UnityEngine;

public class EmitterTrap : BaseTrap
{
    [Tooltip("Для направленного выстрела укажите эмиттер на отдельном дочернем объекте: поворачивается только он.")]
    [SerializeField] GunEmitter emitter;
    [SerializeField] float maxResetTimer = 3;
    float currResetTimer;

    [SerializeField] bool emitOnTarget = false;

    public override bool CanActivateOnEnemies() => false;

    public override void Init()
    {
        base.Init();

        if (emitter == null)
            emitter = GetComponent<GunEmitter>();

        currResetTimer = 0;
    }

    //private void Start()
    //{
    //    Init();
    //}

    private void Update()
    {
        if (wasActivated)
        {

            currResetTimer += Time.deltaTime;

            if (currResetTimer >= maxResetTimer)
            {
                Deactivate();
            }
        }
    }
    public override void Deactivate()
    {
        wasActivated = false;
        currResetTimer = 0;
    }

    public override void Activate() => Activate(null);

    public override void Activate(IDamagable target, Vector3? direction = null)
    {
        base.Activate();

        if (emitter == null)
        {
            emitter = GetComponent<GunEmitter>();
        }

        if (emitOnTarget)
            emitter.EmitOnTarget(target, direction);

        else
            emitter.Emit();

    }

}
