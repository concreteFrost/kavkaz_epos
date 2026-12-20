﻿using UnityEngine;
public class AnimalFriendlyServiceLocator : AnimalServiceLocator<AnimalFriendlyBrainContext>
{
    [Header("Следовать за игроком")]
    [SerializeField, Tooltip("Необязательный компонент сопровождения этого животного.")]
    private BaseCharacterFollower followManager;
    public Vector3 PositionForSave => followManager?.PendingRespawnPosition ?? transform.position;


    protected override bool CanInit()
    {
        if (uniqueId == null) uniqueId = GetComponent<UniqueId>();
        return true;
    }

    /// <summary>Восстанавливает позицию животного и очищает старый маршрут.</summary>
    public void LoadPosition(Vector3 position)
    {
        agentController.StopAgent();
        if (!agent.isActiveAndEnabled || !agent.Warp(position))
            Debug.LogWarning("Не удалось восстановить позицию мирного животного на NavMesh.", this);
    }

    protected override void InitAdditionalComponents(AnimalFriendlyBrainContext context)
    {
        if (followManager != null)
            followManager.Init(brain, context, agent, damageController);
    }

    protected override AnimalFriendlyBrainContext Context()
    {
        return new AnimalFriendlyBrainContext(motor, transform.position, animatorController, audioController, agentController);
    }

    private void Start()
    {
        if (FindAnyObjectByType<CharactersManager>() == null)
        {
            Debug.Log("Менеджер персонажей не найден. Инициализация животного в тестовой сцене.", this);
            Init();
        }
    }
}
