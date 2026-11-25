using UnityEngine;
#if UNITY_EDITOR
using System.Collections.Generic;
#endif

/// <summary>
/// Хранит линию барьера и настройки создания коллайдеров в редакторе.
/// </summary>
[DisallowMultipleComponent]
public sealed class RockBarrier : MonoBehaviour
{
#if UNITY_EDITOR
    [Min(0.1f), InspectorName("Высота"), Tooltip("Высота стены над самой высокой проверенной точкой участка. Размеры барьера задаются в его локальных единицах.")]
    public float height = 10f;

    [Min(0.05f), InspectorName("Толщина")]
    public float thickness = 1f;

    [Min(0f), InspectorName("Заглубление"), Tooltip("Запас вниз под самой низкой точкой поверхности на участке.")]
    public float groundDepth = 2f;

    [Min(0.1f), InspectorName("Шаг проверки Terrain"), Tooltip("Расстояние в метрах между проверками рельефа при построении. Проверки выполняются только по кнопке в редакторе и не увеличивают количество коллайдеров.")]
    public float terrainSampleSpacing = 5f;

    [InspectorName("Замкнуть линию")]
    public bool closed;

    [InspectorName("Цвет обозначения")]
    public Color color = new Color(1f, 0.3f, 0.05f, 1f);

    [Range(0f, 1f), InspectorName("Непрозрачность заливки")]
    public float fillOpacity = 0.12f;

    [SerializeField, HideInInspector] private List<Vector3> points = new List<Vector3>();
    [SerializeField, HideInInspector] private Transform generatedRoot;
    [SerializeField, HideInInspector] private List<BoxCollider> generatedColliders = new List<BoxCollider>();

    public List<Vector3> Points => points;
    public List<BoxCollider> GeneratedColliders => generatedColliders;
    public Transform GeneratedRoot { get => generatedRoot; set => generatedRoot = value; }
#endif
}
