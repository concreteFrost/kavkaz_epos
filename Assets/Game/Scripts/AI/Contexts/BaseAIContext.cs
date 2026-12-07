using UnityEngine;

/// <summary>Общие данные ИИ, не зависящие от типа персонажа и наличия боевых систем.</summary>
public abstract class BaseAIContext
{
    public Transform self { get; set; }
}
