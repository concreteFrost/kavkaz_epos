using UnityEditor;
using UnityEngine;

/// <summary>Рисует общие настройки персонажа. Уровни и награду определяют наследники.</summary>
public abstract class BaseCharacterInspectorEditor : Editor
{
    private BaseCharacterInspector proxy;

    private void OnEnable()
    {
        proxy = (BaseCharacterInspector)target;
    }

    public override void OnInspectorGUI()
    {
        GameObject go = proxy.gameObject;

        DrawStatsInfo(go);
        DrawDamagable(go);
        DrawAnimalCombat(go);
        DrawCombatInventory(go);
        DrawSpellInventory(go);
        DrawInitialInventorySetup(go);
        //DrawCombatBehaviour(go);
        DrawStats(go);
        DrawBehaviourStats(go);
        DrawLoot(go);
        DrawReward(go);

        if (GUI.changed)
        {
            EditorUtility.SetDirty(go);
        }
    }

    private void DrawStatsInfo(GameObject go)
    {
        var statsController = go.GetComponentInChildren<CharacterStatsController>();

        if (statsController == null)
        {
            EditorGUILayout.HelpBox("No CharacterStatsController found", MessageType.Warning);
            return;
        }

        SerializedObject so = new SerializedObject(statsController);

        so.Update();

        DrawLevels(so);

        so.ApplyModifiedProperties();
    }

    /// <summary>Рисует стартовые уровни персонажа.</summary>
    protected abstract void DrawLevels(SerializedObject stats);

    /// <summary>Рисует награду за убийство. По умолчанию награды нет.</summary>
    protected virtual void DrawReward(GameObject go) { }

    /// <summary>Рисует уровень каждой характеристики отдельным полем.</summary>
    protected void DrawSeparateLevels(SerializedObject stats)
    {
        DrawProperty(stats, "initialHealthLevel");
        DrawProperty(stats, "initialStaminaLevel");
        DrawProperty(stats, "initialStrengthLevel");
        DrawProperty(stats, "initialKnowledgeLevel");
    }

    /// <summary>Рисует награду опытом, если персонаж умеет её выдавать.</summary>
    protected void DrawExperienceReward(GameObject go)
    {
        var statsController = go.GetComponentInChildren<CharacterStatsController>();
        if (statsController == null) return;

        if (go.GetComponentInChildren<PointsEmitter>() == null)
        {
            EditorGUILayout.HelpBox("PointsEmitter не найден: опыт за убийство не выдаётся.", MessageType.Warning);
            return;
        }

        var so = new SerializedObject(statsController);
        so.Update();
        DrawProperty(so, "experienceReward", label: "Опыт за 1 уровень");
        so.ApplyModifiedProperties();

        int reward = ExperienceRewardFormula.GetReward(statsController.experienceReward, statsController.InitialLevel);
        EditorGUILayout.LabelField("Игрок получит", $"{reward} (уровень {statsController.InitialLevel})");
    }

    private void DrawCombatInventory(GameObject go)
    {
        var inventory = go.GetComponentInChildren<CharacterWeaponInventory>();

        if (inventory == null)
            return;

        SerializedObject so = new SerializedObject(inventory);

        so.Update();

        DrawProperty(so, "initialWeapon");
        DrawProperty(so, "initialWeaponLevel", label: "Уровень начального оружия");
        DrawProperty(so, "initialShield");

        so.ApplyModifiedProperties();
    }

  

    private void DrawSpellInventory(GameObject go)
    {
        var inventory = go.GetComponentInChildren<CharacterSpellInventory>();

        if (inventory == null)
            return;

        SerializedObject so = new SerializedObject(inventory);

        so.Update();

        DrawProperty(so, "items", true);

        so.ApplyModifiedProperties();
    }

    private void DrawStats(GameObject go)
    {
        var statsController = go.GetComponentInChildren<CharacterStatsController>();

        if (statsController == null)
            return;

        SerializedObject so = new SerializedObject(statsController);

        so.Update();

        DrawProperty(so, "statsSO");

        so.ApplyModifiedProperties();
    }

    private void DrawBehaviourStats(GameObject go)
    {
        var tracker = go.GetComponentInChildren<EnemyStateTracker>();

        if (tracker == null)
            return;

        SerializedObject so = new SerializedObject(tracker);

        so.Update();

        DrawProperty(so, "stats");

        so.ApplyModifiedProperties();

        if (tracker.phaseController != null)
        {
            var phases = new SerializedObject(tracker.phaseController);
            phases.Update();
            DrawProperty(phases, "configuration", true, "Фазы боя");
            phases.ApplyModifiedProperties();
        }
    }

    private void DrawLoot(GameObject go)
    {
        var loot = go.GetComponentInChildren<CharacterLootDistributer>();

        if (loot == null)
            return;

        SerializedObject so = new SerializedObject(loot);

        so.Update();

        DrawProperty(so, "listSO");

        so.ApplyModifiedProperties();
    }

    private void DrawDamagable(GameObject go)
    {
        var damageController = go.GetComponentInChildren<BaseDamageController>();

        if (damageController == null) return;

        EditorGUILayout.LabelField("Damage Controller", EditorStyles.boldLabel);
        EditorGUI.indentLevel++;

        SerializedObject so = new SerializedObject(damageController);

        so.Update();
        DrawProperty(so, "damageImpactType", true);

        if (so.ApplyModifiedProperties())
        {
            Undo.RecordObject(damageController, "Modify damage controller");
            EditorUtility.SetDirty(damageController);
        }

        EditorGUI.indentLevel--;
    }

    private void DrawAnimalCombat(GameObject go)
    {
        var combatController = go.GetComponentInChildren<AnimalCombatController>();
        if (combatController == null) return;

        EditorGUILayout.LabelField("Бой животного", EditorStyles.boldLabel);
        EditorGUI.indentLevel++;

        SerializedObject so = new SerializedObject(combatController);
        so.Update();
        DrawProperty(so, "attackSet", label: "Набор атак");
        DrawProperty(so, "baseDamage", label: "Базовый урон");
        so.ApplyModifiedProperties();

        EditorGUI.indentLevel--;
    }

    private void DrawInitialInventorySetup(GameObject obj)
    {
        var constructor = obj.GetComponentInChildren<CharacterConstructor>();

        if (constructor == null) return;

        EditorGUILayout.LabelField("Inventory Setup");

        EditorGUI.indentLevel++;
        SerializedObject so = new SerializedObject(constructor);

        so.Update();

        DrawProperty(so, "hasAllConsumables", true);
        DrawProperty(so, "hasAllSpells", true);
        DrawProperty(so, "hasAllWeapons", true);
        DrawProperty(so, "hasAllShields", true);

        if (so.ApplyModifiedProperties())
        {
            Undo.RecordObject(constructor, "Modify Inventory Set");
            EditorUtility.SetDirty(constructor);    
        }

        EditorGUI.indentLevel--;    

    }

    protected void DrawProperty(SerializedObject serializedObject, string propertyName, bool includeChildren = false, string label = null)
    {
        SerializedProperty property = serializedObject.FindProperty(propertyName);

        if (property == null)
        {
            EditorGUILayout.HelpBox(
                $"Сериализуемое поле '{propertyName}' не найдено в {serializedObject.targetObject.GetType().Name}.",
                MessageType.Warning);
            return;
        }

        if (label == null)
            EditorGUILayout.PropertyField(property, includeChildren);
        else
            EditorGUILayout.PropertyField(property, new GUIContent(label), includeChildren);
    }
}
