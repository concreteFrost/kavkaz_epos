using UnityEngine;

/// <summary>
/// Объединяет дочерние Renderer для совместного просвета при перекрытии игрока.
/// Добавляется на родительский объект отдельной секции стен, включая все её LOD.
/// </summary>
[DisallowMultipleComponent]
[AddComponentMenu("Camera/Camera Cutout Group")]
public class CameraCutoutGroup : MonoBehaviour
{
    private Renderer[] renderers;

    // Состав неподвижной группы собирается один раз при первом попадании луча.
    internal Renderer[] Renderers => renderers ??= GetComponentsInChildren<Renderer>(true);
}
