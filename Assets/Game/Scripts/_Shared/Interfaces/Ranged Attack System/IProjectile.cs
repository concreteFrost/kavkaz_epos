using UnityEngine;

public interface IProjectile
{
    /// <summary>
    /// Инициализирует снаряд с заполнеными данными
    /// </summary>
    /// <param name="data"></param>
    void Init(ProjectileData data);


}
