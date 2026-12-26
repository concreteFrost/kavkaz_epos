using UnityEditor;
using UnityEngine;

/// <summary>Инспектор мирного персонажа.</summary>
[CustomEditor(typeof(FriendlyNpcInspector))]
public class FriendlyNpcInspectorEditor : BaseCharacterInspectorEditor
{
    /// <summary>Рисует уровни характеристик по отдельности.</summary>
    protected override void DrawLevels(SerializedObject stats) => DrawSeparateLevels(stats);

    /// <summary>Рисует награду опытом.</summary>
    protected override void DrawReward(GameObject go) => DrawExperienceReward(go);
}
