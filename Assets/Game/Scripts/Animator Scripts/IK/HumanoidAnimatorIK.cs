
using UnityEngine;

public class HumanoidAnimatorIK : MonoBehaviour
{
    
    public Animator animator;
    private HumanoidAIMotor aiMotor;
    private IDamagable damageController;
    //private HumanoidStats stats;

    private float currLookWeight;
    private float weightVelocity;
    private const float DefaultLookFadeTime = 0.5f;
    private float lookFadeTime = DefaultLookFadeTime;
    private bool isLookSuspended;
    public float weight;
    public float headWeight;
    public float bodyWeight;

    Vector3 lastLookPos;

    public void Init(HumanoidAIMotor motor, IDamagable damageController)
    {
        this.aiMotor = motor;   
        this.damageController = damageController;

        weight = 0.5f;
        headWeight = 0.1f;
        bodyWeight = 0.1f;
        //this.stats = stats; 
    }

    /// <summary>Заменяет стандартные веса взгляда. Вызывать после Init.</summary>
    public void SetLookWeights(float weight, float headWeight, float bodyWeight)
    {
        this.weight = weight;
        this.headWeight = headWeight;
        this.bodyWeight = bodyWeight;
    }

    /// <summary>Плавно отключает взгляд за указанное время, не дожидаясь обычного затухания.</summary>
    public void SuspendLook(float fadeTime)
    {
        isLookSuspended = true;
        lookFadeTime = fadeTime;
    }

    /// <summary>Возвращает взгляд с обычной плавностью.</summary>
    public void ResumeLook()
    {
        isLookSuspended = false;
        lookFadeTime = DefaultLookFadeTime;
    }

    private void OnAnimatorIK(int layerIndex)
    {
        bool hasTarget = !isLookSuspended && aiMotor.rotateTarget != null;
        float targetWeight = hasTarget ? weight : 0f;

        // Метод вызывается для каждого слоя с IK Pass, а сглаживание должно идти один раз за кадр.
        if (layerIndex == 0)
        {
            currLookWeight = Mathf.SmoothDamp(
                currLookWeight,
                targetWeight,
                ref weightVelocity,
                lookFadeTime
            );
        }

        if (hasTarget && !damageController.IsDamaged)
        {
            lastLookPos = aiMotor.rotateTarget.position;
        }

        animator.SetLookAtWeight(currLookWeight, bodyWeight, headWeight);

        if (currLookWeight > 0.001f)
        {
            animator.SetLookAtPosition(lastLookPos);
        }
 

    }

}
