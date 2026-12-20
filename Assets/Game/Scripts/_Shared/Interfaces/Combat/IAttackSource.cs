using System.Collections.Generic;
using UnityEngine;

public interface IAttackSource
{
    /// <summary>
    /// Назначает источник атаки для предотвращения попадания по самому себе
    /// </summary>
    /// <returns></returns>
    public int SourceId();

    /// <summary>
    /// Указывает на источник атаки
    /// </summary>
    /// <returns></returns>
    public Transform Source();

    /// <summary>
    /// Цели которые стоит игнорировать. Например дружественные NPC или же цели того же класса
    /// </summary>
    public List<CharacterType> TargetsToIgnore { get; set; }

}
