using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEditor;
using UnityEngine;

public static class ColliderHierarchyVerification
{
    private static int assertions;
    private static readonly BindingFlags Flags = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.DeclaredOnly;
    private static void Check(bool value, string message) { if (!value) throw new Exception(message); assertions++; }
    private static MethodInfo Method(Type type, string name) {
        while (type != null) { var method = type.GetMethod(name, Flags); if (method != null) return method; type = type.BaseType; }
        return null;
    }
    private static void Call(BaseDamageCollider value, string method, params object[] args) => Method(value.GetType(), method).Invoke(value, args);
    private sealed class Shield : IShield {
        public int calls; public bool IsProtectionActive => true; public bool IsBroken => false;
        public ShieldData ShieldData() => new ShieldData(); public void ReduceDurability(float amount) => calls++;
    }
    private sealed class Weapon : IWeapon {
        public int calls; private readonly WeaponSO data = new WeaponSO();
        public WeaponSO WeaponData() => data; public void ReduceDurability(float amount) => calls++;
    }
    public static int Test()
    {
        Check(typeof(BaseDamageCollider).IsAbstract, "Base collider must be abstract");
        Check(typeof(DynamicDamageCollider).BaseType == typeof(BaseDamageCollider), "Dynamic inheritance incorrect");
        Check(typeof(StaticDamageCollider).BaseType == typeof(BaseDamageCollider), "Static inheritance incorrect");
        Check(typeof(WeaponDamageCollider).BaseType == typeof(DynamicDamageCollider), "Weapon lost dynamic detection");
        Check(Method(typeof(DynamicDamageCollider), "OnTriggerEnter") == null && Method(typeof(DynamicDamageCollider), "OnTriggerStay") == null, "Dynamic collider still receives trigger messages");
        Check(Method(typeof(StaticDamageCollider), "FixedUpdate") == null, "Static collider still runs a trajectory update");
        var legacyPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Legacy/SpellSkverna_prefab.prefab");
        Check(legacyPrefab != null, "Legacy spell failed to import");
        var legacyCollider = legacyPrefab.GetComponentInChildren<DynamicDamageCollider>(true);
        var legacyProjectile = legacyPrefab.GetComponent<Projectile>();
        Check(legacyCollider != null && legacyProjectile != null, "Legacy GUID did not resolve to DynamicDamageCollider");
        Check(new SerializedObject(legacyProjectile).FindProperty("damageCollider").objectReferenceValue == legacyCollider, "Serialized Projectile reference lost during migration");
        Check(AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(MonoScript.FromMonoBehaviour(legacyCollider))) == "f23bda327bc359240bea9a89d89b6bfe", "Legacy script GUID changed");

        var owner = new GameObject("Legacy Sword"); owner.AddComponent<BoxCollider>();
        var dynamic = owner.AddComponent<ProbeSweepCollider>(); dynamic.Init();
        var source = new GameObject("Regression Source").AddComponent<ProbeTarget>(); source.transform.position = new Vector3(0, 0, -5);
        var first = new GameObject("First Enemy").AddComponent<ProbeTarget>(); first.type = CharacterType.Enemy;
        var firstCollider = first.gameObject.AddComponent<BoxCollider>(); var extraCollider = first.gameObject.AddComponent<SphereCollider>();
        var second = new GameObject("Second Enemy").AddComponent<ProbeTarget>(); second.type = CharacterType.Enemy;
        var secondCollider = second.gameObject.AddComponent<BoxCollider>();
        var data = new DamageData { finalDamage = 10 }; var ignore = new List<CharacterType> { CharacterType.Player };
        dynamic.intersections = new Collider[] { firstCollider, secondCollider }; dynamic.EnableCollider(data, ignore, source);
        Call(dynamic, "FixedUpdate"); Check(dynamic.sweepCalls == 0, "Stationary dynamic attack started sweeping");
        owner.transform.position += Vector3.forward; Call(dynamic, "FixedUpdate");
        Check(first.hits == 1 && second.hits == 1, "Sword no longer hits multiple enemies");
        owner.transform.position += Vector3.forward; Call(dynamic, "FixedUpdate");
        Check(first.hits == 1 && second.hits == 1, "Dynamic sweep repeated damage");
        dynamic.EnableCollider(data, ignore, source); owner.transform.position += Vector3.forward; Call(dynamic, "FixedUpdate");
        Check(first.hits == 2 && second.hits == 2, "Dynamic reactivation retained old hits");
        dynamic.intersections = new Collider[] { firstCollider, extraCollider };
        dynamic.EnableCollider(data, ignore, source); owner.transform.position += Vector3.forward; Call(dynamic, "FixedUpdate");
        Check(first.hits == 4, "Dynamic per-collider policy changed");
        dynamic.intersections = new Collider[] { firstCollider, secondCollider }; dynamic.interruptOnDamage = true;
        dynamic.EnableCollider(data, ignore, source); owner.transform.position += Vector3.forward; Call(dynamic, "FixedUpdate");
        Check(first.hits == 5 && second.hits == 2 && dynamic.attackInterrupted, "Dynamic interruption no longer stops sweep");
        var ground = new GameObject("Environment"); var groundCollider = ground.AddComponent<BoxCollider>();
        dynamic.interruptOnDamage = false; dynamic.EnableCollider(data, ignore, source); Call(dynamic, "HandleCollision", groundCollider);
        Check(dynamic.isAttackRegistered, "Dynamic projectile no longer registers environment hits"); dynamic.DisableCollider();

        var areaObject = new GameObject("Static Area"); areaObject.AddComponent<SphereCollider>();
        var area = areaObject.AddComponent<StaticDamageCollider>(); area.Init(); area.EnableCollider(data, ignore, source);
        Call(area, "OnTriggerEnter", groundCollider); Check(!area.isAttackRegistered, "Area touching terrain registered damage");
        int firstBefore = first.hits; int secondBefore = second.hits;
        Call(area, "OnTriggerEnter", firstCollider); Call(area, "OnTriggerStay", firstCollider); Call(area, "OnTriggerEnter", extraCollider); Call(area, "OnTriggerStay", secondCollider);
        Check(first.hits == firstBefore + 1 && second.hits == secondBefore + 1, "Static multi-target/deduplication failed");
        area.DisableCollider(); Call(area, "OnTriggerStay", firstCollider); Check(first.hits == firstBefore + 1, "Disabled area dealt damage");
        area.EnableCollider(data, ignore, source); area.enabled = false; Call(area, "OnTriggerStay", firstCollider);
        Check(first.hits == firstBefore + 1, "Disabled component handled triggers"); area.enabled = true;
        area.attackInterrupted = true; Call(area, "OnTriggerStay", firstCollider); Check(first.hits == firstBefore + 1, "Interrupted area dealt damage");
        area.EnableCollider(data, ignore, source); first.type = CharacterType.Player; Call(area, "OnTriggerStay", firstCollider);
        Check(first.hits == firstBefore + 1, "Static target filter changed"); first.type = CharacterType.Enemy;
        area.EnableCollider(data, ignore, source, AttackOrigin.ground); first.grounded = false; Call(area, "OnTriggerStay", firstCollider);
        Check(first.hits == firstBefore + 1, "Ground area hit airborne target"); first.grounded = true; Call(area, "OnTriggerStay", firstCollider);
        Check(first.hits == firstBefore + 2, "Area ignored landing during window");
        area.EnableCollider(data, ignore, source); first.dead = true; Call(area, "OnTriggerEnter", firstCollider); Check(first.hits == firstBefore + 2, "Area hit a dead target"); first.dead = false;
        var shield = new Shield(); first.shield = shield; first.transform.position = Vector3.zero; first.transform.forward = Vector3.back;
        area.EnableCollider(data, ignore, source); Call(area, "OnTriggerEnter", firstCollider); Call(area, "OnTriggerStay", extraCollider);
        Check(shield.calls == 1 && first.hits == firstBefore + 3, "Static shield processed twice"); area.DisableCollider();
        dynamic.EnableCollider(data, ignore, source); Call(dynamic, "HandleCollision", firstCollider);
        Check(shield.calls == 2 && first.hits == firstBefore + 4, "Dynamic collider lost common shield logic"); dynamic.DisableCollider(); first.shield = null;

        var blade = new GameObject("Actual Swept Blade"); blade.transform.position = new Vector3(1000, 0, 0); blade.AddComponent<BoxCollider>();
        var bladeDamage = blade.AddComponent<DynamicDamageCollider>(); bladeDamage.Init();
        first.transform.position = new Vector3(1000, 0, 1); second.transform.position = new Vector3(1000, 0, 2); extraCollider.enabled = false; Physics.SyncTransforms();
        firstBefore = first.hits; secondBefore = second.hits;
        bladeDamage.EnableCollider(data, ignore, source); blade.transform.position += Vector3.forward * 3; Physics.SyncTransforms(); Call(bladeDamage, "FixedUpdate");
        Check(first.hits == firstBefore + 1 && second.hits == secondBefore + 1, "Actual dynamic BoxCastAll failed multi-target hit"); bladeDamage.DisableCollider();

        var weaponObject = new GameObject("Weapon Collider"); weaponObject.AddComponent<BoxCollider>();
        var weaponCollider = weaponObject.AddComponent<WeaponDamageCollider>(); weaponCollider.Init(); var weapon = new Weapon(); weaponCollider.SetWeaponData(weapon);
        firstBefore = first.hits; secondBefore = second.hits;
        weaponCollider.EnableCollider(data, ignore, source); Call(weaponCollider, "HandleCollision", firstCollider); Call(weaponCollider, "HandleCollision", secondCollider); Call(weaponCollider, "HandleCollision", firstCollider);
        Check(weapon.calls == 2 && first.hits == firstBefore + 1 && second.hits == secondBefore + 1, "Weapon override or durability changed"); weaponCollider.DisableCollider();

        var projectileObject = new GameObject("Legacy Projectile"); projectileObject.SetActive(false);
        var sphere = projectileObject.AddComponent<SphereCollider>(); var projectileDamage = projectileObject.AddComponent<DynamicDamageCollider>();
        var projectile = projectileObject.AddComponent<Projectile>();
        typeof(Projectile).GetField("damageCollider", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(projectile, projectileDamage);
        projectile.Init(new ProjectileData { source = source, target = first, moveSO = ScriptableObject.CreateInstance<SpitMoveSO>(), lifetime = 10, damageData = data });
        Check(sphere.enabled, "Projectile no longer enables damage at launch"); projectile.ResetForPool(); Check(!sphere.enabled, "Projectile pool reset failed");
        return assertions;
    }
}
