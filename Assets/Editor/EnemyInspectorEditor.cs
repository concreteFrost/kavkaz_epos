using UnityEditor;
using UnityEngine;

/// <summary>Инспектор врага: общий уровень задаёт здоровье и силу одним числом.</summary>
[CustomEditor(typeof(EnemyInspector))]
public class EnemyInspectorEditor : BaseCharacterInspectorEditor
{
    private bool showSeparateLevels;

    /// <summary>Рисует общий уровень врага и сворачиваемый список отдельных характеристик.</summary>
    protected override void DrawLevels(SerializedObject stats)
    {
        SerializedProperty health = stats.FindProperty("initialHealthLevel");
        SerializedProperty strength = stats.FindProperty("initialStrengthLevel");
        bool levelsDiffer = health.intValue != strength.intValue;

        EditorGUI.BeginChangeCheck();
        EditorGUI.showMixedValue = levelsDiffer;
        int level = EditorGUILayout.DelayedIntField("Уровень врага", health.intValue);
        EditorGUI.showMixedValue = false;
        if (EditorGUI.EndChangeCheck())
        {
            level = Mathf.Max(1, level);
            health.intValue = level;
            strength.intValue = level;
        }
        else if (levelsDiffer)
        {
            EditorGUILayout.HelpBox(
                $"Уровни различаются: здоровье {health.intValue}, сила {strength.intValue}. Введите общий уровень, чтобы выровнять их.",
                MessageType.Warning);
        }

        showSeparateLevels = EditorGUILayout.Foldout(showSeparateLevels, "Отдельные характеристики", true);
        if (!showSeparateLevels) return;

        EditorGUI.indentLevel++;
        DrawSeparateLevels(stats);
        EditorGUI.indentLevel--;
    }

    /// <summary>Рисует награду опытом.</summary>
    protected override void DrawReward(GameObject go) => DrawExperienceReward(go);
}
