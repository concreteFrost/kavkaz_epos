using UnityEngine;
using UnityEngine.AI;

[DisallowMultipleComponent]
[RequireComponent(typeof(CharacterFootstepProvider))]
public sealed class AnimalServiceLocator : MonoBehaviour
{
    [Header("Навигация и движение")]
    [SerializeField] private NavMeshAgent agent;
    [SerializeField] private AnimalMotor motor;

    [Header("Анимация")]
    [SerializeField] private Animator animator;
    [SerializeField] private AnimalAnimatorController animatorController;

    [Header("Аудио")]
    [SerializeField] private CharacterAudioManager audioController;

    [Header("Мозг")]
    [SerializeField] private AnimalBrain brain;

    private bool isInitialized;

    /// <summary>Инициализирует животное при появлении в активной сцене.</summary>
    // private void Start() => Init();

    /// <summary>Проверяет ссылки и один раз инициализирует мотор, анимацию и ИИ в порядке их зависимостей.</summary>
    public void Init()
    {
        if (isInitialized) return;

        if (agent == null || motor == null || animator == null || animatorController == null || brain == null)
        {
            Debug.LogError("Назначьте ссылки на компоненты животного в AnimalServiceLocator.", this);
            return;
        }

        motor.Init(agent);
        animatorController.Init(animator, motor);
        brain.Init(new AnimalBrainContext(motor, transform.position, animatorController, audioController));
        isInitialized = true;
    }
}
