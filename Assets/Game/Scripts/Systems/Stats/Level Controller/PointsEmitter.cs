using System;
using UnityEngine;

/// <summary>Сообщает игроку об опыте, полученном за убийство персонажа.</summary>
public class PointsEmitter : MonoBehaviour
{
    public static Action<int> PointsDropped;

    /// <summary>Выдаёт опыт за персонажа с учётом его уровня.</summary>
    public void DropPoints(CharacterStatsController stats)
    {
        PointsDropped?.Invoke(ExperienceRewardFormula.GetReward(stats.experienceReward, stats.Level));
    }
}
