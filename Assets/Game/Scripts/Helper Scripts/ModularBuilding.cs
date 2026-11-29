using UnityEngine;

/// <summary>
/// Хранит параметры локальной сетки постройки; не выполняет вычислений во время игры.
/// </summary>
[DisallowMultipleComponent]
[AddComponentMenu("Level Design/Modular Building")]
public sealed class ModularBuilding : MonoBehaviour
{
    public const float MinimumStep = 0.01f;

    [Min(MinimumStep), InspectorName("Шаг сетки по горизонтали, м")]
    [Tooltip("Расстояние между узлами сетки по локальным осям X и Z постройки.")]
    public float gridStep = 1f;

    [Min(MinimumStep), InspectorName("Шаг высоты, м")]
    [Tooltip("Расстояние между уровнями размещения. Поворот и положение задаются объектом постройки.")]
    public float heightStep = 1f;
}
