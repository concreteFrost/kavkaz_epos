using System;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Сохраняет штатный редактор слоёв URP и добавляет настройки проекции обрывов.
/// </summary>
public sealed class TerrainCliffShaderGUI : ShaderGUI, ITerrainLayerCustomUI
{
    private ShaderGUI terrainGUI;

    private ShaderGUI TerrainGUI
    {
        get
        {
            if (terrainGUI != null) return terrainGUI;
            var type = Type.GetType(
                "UnityEditor.Rendering.Universal.TerrainLitShaderGUI, Unity.RenderPipelines.Universal.Editor");
            if (type != null) terrainGUI = (ShaderGUI)Activator.CreateInstance(type, true);
            return terrainGUI;
        }
    }

    public override void OnGUI(MaterialEditor materialEditor, MaterialProperty[] properties)
    {
        if (TerrainGUI == null)
        {
            base.OnGUI(materialEditor, properties);
            return;
        }

        TerrainGUI.OnGUI(materialEditor, properties);
        EditorGUILayout.Space();
        DrawProperty(materialEditor, properties, "_CliffTriplanar", "Cliff Triplanar",
            "Боковые проекции текстур на крутых склонах уменьшают растягивание.");
        DrawProperty(materialEditor, properties, "_CliffStartAngle", "Cliff Start Angle",
            "Уклон в градусах, с которого начинается переход к боковым проекциям.");
        DrawProperty(materialEditor, properties, "_CliffEndAngle", "Cliff End Angle",
            "Уклон в градусах, на котором переход завершается.");
        DrawProperty(materialEditor, properties, "_CliffBlendSharpness", "Cliff Blend Sharpness",
            "Резкость смешивания проекций: большие значения уменьшают размытость на стыках.");
    }

    private static void DrawProperty(MaterialEditor editor, MaterialProperty[] properties,
        string name, string label, string tooltip)
    {
        var property = FindProperty(name, properties, false);
        if (property != null) editor.ShaderProperty(property, new GUIContent(label, tooltip));
    }

    public bool OnTerrainLayerGUI(TerrainLayer terrainLayer, Terrain terrain)
    {
        return TerrainGUI is ITerrainLayerCustomUI layerGUI && layerGUI.OnTerrainLayerGUI(terrainLayer, terrain);
    }
}
