using UnityEditor;

/// <summary>Инспектор игрока: уровень каждой характеристики задаётся отдельно.</summary>
[CustomEditor(typeof(PlayerInspector))]
public class PlayerInspectorEditor : BaseCharacterInspectorEditor
{
    /// <summary>Рисует уровни характеристик по отдельности.</summary>
    protected override void DrawLevels(SerializedObject stats) => DrawSeparateLevels(stats);
}
