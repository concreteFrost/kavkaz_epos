using UnityEditor;
using UnityEngine;

/// <summary>Показывает последовательность фаз на персонаже или в конфигурации арены.</summary>
[CustomPropertyDrawer(typeof(EnemyPhaseConfiguration))]
public class EnemyPhaseConfigurationDrawer : PropertyDrawer
{
    public override float GetPropertyHeight(SerializedProperty property, GUIContent label) =>
        EditorGUI.GetPropertyHeight(property.FindPropertyRelative("phases"), true);

    public override void OnGUI(Rect position, SerializedProperty property, GUIContent label) =>
        EditorGUI.PropertyField(position, property.FindPropertyRelative("phases"), new GUIContent("Фазы"), true);
}

/// <summary>Показывает профиль, условие перехода и собственные спецдействия записи фазы.</summary>
[CustomPropertyDrawer(typeof(EnemyPhaseEntry))]
public class EnemyPhaseEntryDrawer : PropertyDrawer
{
    private static readonly string[] Fields = { "debugName", "profile", "maxActivationValue", "specialActions" };
    private static readonly string[] Labels = { "Название", "Профиль фазы", "Порог здоровья", "Спецдействия" };

    public override float GetPropertyHeight(SerializedProperty property, GUIContent label)
    {
        float height = EditorGUIUtility.singleLineHeight;
        if (property.isExpanded)
            foreach (string field in Fields) height += EditorGUI.GetPropertyHeight(property.FindPropertyRelative(field), true) + EditorGUIUtility.standardVerticalSpacing;
        return height;
    }

    public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
    {
        EditorGUI.BeginProperty(position, label, property);
        position.height = EditorGUIUtility.singleLineHeight;
        string name = property.FindPropertyRelative("debugName").stringValue;
        var profile = property.FindPropertyRelative("profile").objectReferenceValue;
        if (string.IsNullOrEmpty(name)) name = profile != null ? profile.name : "Фаза";
        property.isExpanded = EditorGUI.Foldout(position, property.isExpanded, name, true);
        if (property.isExpanded)
        {
            EditorGUI.indentLevel++;
            for (int i = 0; i < Fields.Length; i++)
            {
                position.y += position.height + EditorGUIUtility.standardVerticalSpacing;
                var field = property.FindPropertyRelative(Fields[i]);
                position.height = EditorGUI.GetPropertyHeight(field, true);
                EditorGUI.PropertyField(position, field, new GUIContent(Labels[i]), true);
            }
            EditorGUI.indentLevel--;
        }
        EditorGUI.EndProperty();
    }
}

/// <summary>Показывает только исполнителя и диапазон кулдауна спецдействия фазы.</summary>
[CustomPropertyDrawer(typeof(EnemyPhaseSpecialAction))]
public class EnemyPhaseSpecialActionDrawer : PropertyDrawer
{
    private static readonly string[] Fields = { "specialMove", "minCooldown", "maxCooldown" };
    private static readonly string[] Labels = { "Спецдействие", "Минимальный кулдаун", "Максимальный кулдаун" };
    private static float Step => EditorGUIUtility.singleLineHeight + EditorGUIUtility.standardVerticalSpacing;

    public override float GetPropertyHeight(SerializedProperty property, GUIContent label) =>
        EditorGUIUtility.singleLineHeight + (property.isExpanded ? Step * Fields.Length : 0f);

    public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
    {
        EditorGUI.BeginProperty(position, label, property);
        position.height = EditorGUIUtility.singleLineHeight;
        var move = property.FindPropertyRelative("specialMove").objectReferenceValue;
        property.isExpanded = EditorGUI.Foldout(position, property.isExpanded, move != null ? move.name : "Спецдействие", true);
        if (property.isExpanded)
        {
            EditorGUI.indentLevel++;
            for (int i = 0; i < Fields.Length; i++)
            {
                position.y += position.height + EditorGUIUtility.standardVerticalSpacing;
                EditorGUI.PropertyField(position, property.FindPropertyRelative(Fields[i]), new GUIContent(Labels[i]));
            }
            EditorGUI.indentLevel--;
        }
        EditorGUI.EndProperty();
    }
}
