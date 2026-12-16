using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

public static class BalanceVerification
{
    private static readonly List<string> checks = new List<string>();

    public static void Run()
    {
        try
        {
            CheckStats();
            CheckDurability();
            CheckWeapon();
            CheckShield();
            CheckSlots();
            File.WriteAllLines(Path.Combine(Application.dataPath, "../../Results.txt"), checks);
            Debug.Log("Проверки баланса завершены: " + checks.Count);
            EditorApplication.Exit(0);
        }
        catch (Exception error)
        {
            File.WriteAllText(Path.Combine(Application.dataPath, "../../Results.txt"), string.Join("\n", checks) + "\n" + error);
            Debug.LogException(error);
            EditorApplication.Exit(1);
        }
    }

    private static void CheckStats()
    {
        ResourceStatModel[] models = { new HealthModel(100), new StaminaModel(100), new KnowledgeModel(100), new StrengthModel(100) };
        foreach (var model in models)
        {
            model.SetPerLevelBonus(5);
            model.UpdateMaxAndCurrent(1);
            Equal(model.CurrentMax, 100, "Стартовое значение сохранено");
            model.UpdateMaxAndCurrent(2);
            Equal(model.CurrentMax, 105, "Первое вложенное очко даёт пять единиц");
            model.UpdateMaxAndCurrent(11);
            Equal(model.CurrentMax, 140.1263f, "Десять очков дают ожидаемый максимум");
            model.UpdateMaxAndCurrent(21);
            Equal(model.CurrentMax, 164.1514f, "Двадцать очков дают ожидаемый максимум");
        }
        var unchanged = new HealthModel(100);
        unchanged.UpdateMaxAndCurrent(2);
        Equal(unchanged.CurrentMax, 110, "Прежний рост остальных персонажей сохранён");
        var controller = new GameObject("Загрузка характеристик").AddComponent<CharacterStatsController>();
        controller.statsSO = ScriptableObject.CreateInstance<HumanoidStatsSO>();
        controller.statsSO.statPerLevelBonus = 5;
        controller.statsSO.baseStrength = 100;
        controller.Init();
        controller.LoadStatsData(new CharacterStatsData
        {
            healthLevel = 11, staminaLevel = 11, knowledgeLevel = 11, strengthLevel = 11,
            currentHealth = 180, currentStamina = 130, currentKnowledge = 180, currentStrength = 180
        });
        Equal(controller.Health.Current, 140.1263f, "Старый запас здоровья ограничивается новым максимумом при загрузке");
        Equal(controller.Knowledge.Current, 140.1263f, "Старый запас знаний ограничивается новым максимумом при загрузке");
        Equal(controller.Strength.Current, 140.1263f, "Старый запас силы ограничивается новым максимумом при загрузке");
        Equal(controller.Stamina.Current, 130, "Допустимый сохранённый запас не изменяется");
        UnityEngine.Object.DestroyImmediate(controller.gameObject);
    }

    private static Shield NewShield(float durability)
    {
        var shield = new GameObject("Щит проверки").AddComponent<Shield>();
        shield.shieldSO = ScriptableObject.CreateInstance<ShieldSO>();
        Set(shield.shieldSO, "defenceAmount", 0.8f);
        Set(shield.shieldSO, "brakdownPenalty", 2f);
        shield.Init(new ShieldData { itemSO = shield.shieldSO, durability = durability });
        return shield;
    }

    private static void CheckDurability()
    {
        var shield = NewShield(1);
        int brokenCount = 0;
        int changedCount = 0;
        Action<CombatItem> handler = item => { if (item == shield) brokenCount++; };
        CombatItem.Broken += handler;
        shield.GetItemData().DurabilityChanged += value => changedCount++;
        shield.ReduceDurability(2);
        Equal(shield.GetDurability(), 0, "Прочность ограничена нулём");
        Require(shield.IsBroken && brokenCount == 1, "Поломка уведомляет один раз");
        shield.ReduceDurability(2);
        Require(brokenCount == 1 && changedCount == 1, "Повторный удар не дублирует поломку");
        shield.IncreaseDurability(25);
        Require(!shield.IsBroken && changedCount == 2, "Ремонт сбрасывает состояние поломки");
        shield.ReduceDurability(100);
        Require(brokenCount == 2, "После ремонта возможна новая поломка");
        shield.IncreaseDurability(150);
        Equal(shield.GetDurability(), 100, "Ремонт ограничен максимальной прочностью");
        shield.SetBreakdownEnabled(false);
        shield.ReduceDurability(100);
        Equal(shield.GetDurability(), 100, "Отключённый износ соблюдается");
        var loaded = NewShield(0);
        Require(loaded.IsBroken && brokenCount == 2, "Загрузка сломанного предмета сохраняет состояние без повторного уведомления");
        CombatItem.Broken -= handler;
        int sourceNotifications = 0;
        var sourceData = new ShieldData { itemSO = shield.shieldSO, durability = 100 };
        sourceData.DurabilityChanged += value => sourceNotifications++;
        var copiedData = (CombatItemData)sourceData.CreateInstance();
        copiedData.SetDurability(0);
        Require(sourceNotifications == 0 && sourceData.durability == 100, "Копия предмета не наследует подписки интерфейса исходного предмета");
        UnityEngine.Object.DestroyImmediate(loaded.gameObject);
        UnityEngine.Object.DestroyImmediate(shield.gameObject);
    }

    private static void CheckWeapon()
    {
        var go = new GameObject("Оружие проверки");
        go.AddComponent<SphereCollider>();
        var collider = go.AddComponent<WeaponDamageCollider>();
        var weapon = go.AddComponent<Weapon>();
        var definition = ScriptableObject.CreateInstance<WeaponSO>();
        Set(definition, "baseDamage", 100f);
        Set(weapon, "weaponSO", definition);
        Set(weapon, "damageCollider", collider);
        var stats = new GameObject("Характеристики проверки").AddComponent<CharacterStatsController>();
        stats.Health = new HealthModel(100);
        stats.Strength = new StrengthModel(100);
        weapon.Owner = new VerificationInteractor { StatsController = stats, AttackSource = new VerificationSource(go.transform) };
        weapon.Init(new WeaponData { itemSO = definition, durability = 100, WeaponLevel = 1 });
        var attack = new WeaponAttack { damageData = new DamageData { damageMultiplier = 0.75f } };
        weapon.GetPowerAttack(attack);
        weapon.PerformAttack();
        Equal(Get<DamageData>(collider, "damageData").finalDamage, 175, "Исправное оружие сохраняет бонус атаки");
        weapon.ReduceDurability(100);
        weapon.PerformAttack();
        var broken = Get<DamageData>(collider, "damageData");
        Equal(broken.finalDamage, 10, "Сломанное оружие наносит десять процентов базового урона");
        Equal(broken.damageMultiplier, 0, "Множитель атаки игнорируется при поломке");
        Equal(attack.damageData.damageMultiplier, 0.75f, "Исходная атака не изменена");
        weapon.IncreaseDurability(25);
        weapon.PerformAttack();
        Equal(Get<DamageData>(collider, "damageData").finalDamage, 175, "Ремонт возвращает исходный урон и бонус атаки");
        UnityEngine.Object.DestroyImmediate(go);
        UnityEngine.Object.DestroyImmediate(stats.gameObject);
    }

    private static void CheckShield()
    {
        var source = new GameObject("Источник проверки");
        source.AddComponent<SphereCollider>();
        var collider = source.AddComponent<VerificationDamageCollider>();
        collider.Init();
        var targetObject = new GameObject("Цель проверки");
        targetObject.transform.position = Vector3.forward;
        targetObject.transform.forward = Vector3.back;
        var hitCollider = targetObject.AddComponent<SphereCollider>();
        var target = targetObject.AddComponent<VerificationTarget>();
        var shield = NewShield(1);
        shield.PerformDefence();
        target.Protection = shield;
        var damage = new DamageData { finalDamage = 100 };
        var attackSource = new VerificationSource(source.transform);
        collider.EnableCollider(damage, new List<CharacterType>(), attackSource);
        collider.Hit(hitCollider);
        Equal(target.LastDamage.finalDamage, 20, "Последний блок целым щитом сохраняет базовую защиту");
        Require(shield.IsBroken, "Блок расходует оставшуюся прочность щита");
        collider.EnableCollider(damage, new List<CharacterType>(), attackSource);
        collider.Hit(hitCollider);
        Equal(target.LastDamage.finalDamage, 92, "Сломанный щит с базовыми восемьюдесятью процентами поглощает восемь процентов");
        shield.IncreaseDurability(25);
        collider.EnableCollider(damage, new List<CharacterType>(), attackSource);
        collider.Hit(hitCollider);
        Equal(target.LastDamage.finalDamage, 20, "Ремонт возвращает базовую защиту щита");
        UnityEngine.Object.DestroyImmediate(source);
        UnityEngine.Object.DestroyImmediate(targetObject);
        UnityEngine.Object.DestroyImmediate(shield.gameObject);
    }

    private static void CheckSlots()
    {
        var go = new GameObject("Слот проверки", typeof(RectTransform));
        go.SetActive(false);
        var slot = go.AddComponent<QuickSlotBreakableUI>();
        Image NewImage(string name)
        {
            var image = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image)).GetComponent<Image>();
            image.transform.SetParent(go.transform, false);
            return image;
        }
        var icon = NewImage("Image_ItemIcon");
        Set(slot, "itemImage", icon);
        Set(slot, "backgroundImage", NewImage("Image_Background"));
        Set(slot, "cantUseImage", NewImage("Image_CantUse"));
        var quantityObject = new GameObject("Количество", typeof(RectTransform));
        quantityObject.SetActive(false);
        quantityObject.transform.SetParent(go.transform, false);
        Set(slot, "quantityText", quantityObject.AddComponent<TextMeshProUGUI>());
        var slider = new GameObject("Прочность", typeof(RectTransform), typeof(Slider)).GetComponent<Slider>();
        slider.transform.SetParent(go.transform, false);
        Set(slot, "breakdownSlider", slider);
        var shield = NewShield(1);
        slot.UpdateWeaponData(shield.shieldSO, shield);
        go.SetActive(true);
        typeof(SlotItemUI).GetMethod("OnEnable", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(slot, null);
        shield.ReduceDurability(2);
        var overlay = icon.transform.Find("Image_BrokenOverlay").GetComponent<Image>();
        Require(overlay.enabled && overlay.color.r == 1 && overlay.color.g == 0, "Красный оверлей появляется при поломке");
        Equal(slider.value, 0, "Полоска прочности обновляется по событию");
        shield.IncreaseDurability(25);
        Require(!overlay.enabled, "Ремонт убирает оверлей");
        Equal(slider.value, 25, "Полоска обновляется после ремонта");
        typeof(SlotItemUI).GetMethod("OnDisable", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(slot, null);
        go.SetActive(false);
        shield.ReduceDurability(100);
        go.SetActive(true);
        typeof(SlotItemUI).GetMethod("OnEnable", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(slot, null);
        Require(overlay.enabled, "Повторное открытие слота учитывает актуальную прочность");
        slot.RemoveData();
        Require(!overlay.enabled && !slider.gameObject.activeSelf, "Пустой слот убирает оверлей и полоску");
        shield.IncreaseDurability(50);
        Require(!overlay.enabled, "Пустой слот не реагирует на прежний предмет");
        UnityEngine.Object.DestroyImmediate(go);
        UnityEngine.Object.DestroyImmediate(shield.gameObject);
    }

    private static FieldInfo Field(object obj, string name)
    {
        for (var type = obj.GetType(); type != null; type = type.BaseType)
        {
            var field = type.GetField(name, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly);
            if (field != null) return field;
        }
        throw new MissingFieldException(name);
    }

    private static void Set(object obj, string name, object value) => Field(obj, name).SetValue(obj, value);
    private static T Get<T>(object obj, string name) => (T)Field(obj, name).GetValue(obj);
    private static void Equal(float actual, float expected, string name) => Require(Mathf.Abs(actual - expected) < 0.001f, name + ": " + actual);
    private static void Require(bool condition, string name)
    {
        if (!condition) throw new Exception(name);
        checks.Add(name);
    }
}

public class VerificationDamageCollider : DamageCollider
{
    public void Hit(Collider target) => HandleCollision(target);
}

public class VerificationSource : IAttackSource
{
    private readonly Transform origin;
    public VerificationSource(Transform origin) { this.origin = origin; }
    public int SourceId() => 1;
    public Transform Source() => origin;
    public List<CharacterType> TargetsToIgnore { get; set; } = new List<CharacterType>();
}

public class VerificationInteractor : IPlayerInteractor
{
    public CharacterStatsController StatsController { get; set; }
    public CharacterStatsModifier StatsModifier { get; set; }
    public ICharacterLifeCycle LifeCycleController { get; set; }
    public IWeaponSetter WeaponSetter { get; set; }
    public IAttackSource AttackSource { get; set; }
    public IDamagable Damagable { get; set; }
    public IInteractable InteractableItem { get; set; }
    public PlayerMotor Motor => null;
    public CharacterWeaponInventory WeaponInventory => null;
    public PlayerConsumableInventory ConsumableInventory => null;
    public PlayerMoneyManager MoneyManager => null;
    public string CollectorId() => "проверка";
    public void StartInteracion() { }
    public void FinishInteraction() { }
    public void DistributeItemToInventory(ItemData data) { }
    public Vector3 InteractorPosition() => Vector3.zero;
}

public class VerificationTarget : MonoBehaviour, IDamagable
{
    public DamageData LastDamage;
    public Collider DamageCollider() => GetComponent<Collider>();
    public bool HasGroundContact => true;
    public CharacterType CharacterType { get; set; }
    public void ToggleDamagableCollider(bool active) { }
    public void TakeMaxDamage() { }
    public void TakeDamage(DamageData data, IAttackSource source = null) { LastDamage = data; }
    public void PerformKnockout(Vector3 source, float force) { }
    public IShield Protection { get; set; }
    public bool IsDead { get; set; }
    public bool IsDamaged { get; set; }
    public bool IsKnockedOut { get; set; }
    public bool InBlockingWindow { get; set; }
    public bool CanPlayDamagedAnimation { get; set; }
    public Transform GetAimTransform() => transform;
    public Transform GetOrigin() => transform;
    public event Action<IAttackSource> DamageTaken;
    public DamagableSurfaceSO ImpactVFX() => null;
    public IUiProvider HealthProviderUI { get; set; }
}
