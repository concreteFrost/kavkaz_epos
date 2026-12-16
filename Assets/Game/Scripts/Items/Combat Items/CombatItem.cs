using System.Collections.Generic;
using UnityEngine;


public abstract class CombatItem : MonoBehaviour, ICombatItem , IBreakable
{
    public static event System.Action<CombatItem> Broken;

    protected CombatItemData data;
    protected Collider physicsCollider;
    protected MeshRenderer[] meshRenderer;

    //public int weaponLevel = 1;

    #region ICombatItem Contract
    public CombatItemData GetItemData() => data;
    public IInteractor Owner { get; set; } = null;

    #endregion

    #region IBreakable Contract
    public string InstanceID() => data.instanceId;
    public bool IsBreakdownEnabled { get; set; } = true;
    public bool IsBroken => data != null && data.durability <= 0f;
    public float GetDurability() => data.durability;
    public void SetBreakdownEnabled(bool isEnabled) => IsBreakdownEnabled = isEnabled;

    #endregion

    public virtual void Init(CombatItemData data)
    {
        this.data = data;
        physicsCollider = GetComponent<Collider>();
        meshRenderer = GetComponentsInChildren<MeshRenderer>();
    
    }

    public virtual void SetEquiped(bool equiped)
    {
        foreach(var r in meshRenderer)
        {
            r.enabled = equiped;
        }
      
        data.isEquiped = equiped;   
    }

    protected void AssignParent(Transform t)
    {
        transform.SetParent(t);
        transform.position = t.position;
        transform.rotation = t.rotation;
    }


    public void ReduceDurability(float amount)
    {
        if (!IsBreakdownEnabled || amount <= 0f || IsBroken) return;

        data.SetDurability(data.durability - amount);
        if (IsBroken) Broken?.Invoke(this);
    }

    public void IncreaseDurability(float amount)
    {
        if (amount <= 0f) return;
        data.SetDurability(data.durability + amount);
    }

    public abstract void AssignToOwner(IInteractor target);




}
