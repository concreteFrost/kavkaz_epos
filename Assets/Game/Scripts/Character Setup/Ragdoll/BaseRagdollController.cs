using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public class CharacterBoneTransform
{
    public Vector3 position { get; set; }
    public Quaternion rotation { get; set; }

}

public abstract class BaseRagdollController : IRagdollController
{

    private MonoBehaviour context; // ссылка для использования корутин

    protected Collider col; // основной коллайдер персонажа

    protected BaseHumanoidAnimatorController anim;
    protected List<Rigidbody> rigidbodies = new List<Rigidbody>(); //rigidbodies относящиеся к ragdoll
    protected Transform self;
    private Joint[] autoAnchoredJoints;


    protected Transform hipsBone; // центральная кость (таз)
   
    protected Transform[] _bones; // кости относящиеся к ragdoll
    //private Transform _chestBone;
    protected Rigidbody hipsRb;
    private Vector3 hipsLocalForward;

    protected CharacterBoneTransform[] _faceupBoneTransforms;
    protected CharacterBoneTransform[] _facedownBoneTransforms;
    protected CharacterBoneTransform[] _ragdollBoneTransforms;

    private Coroutine recoveryCoroutine;

    protected float blendDuration = 0.5f; // время перехода между ragdoll и анимацией
    protected bool isFacingUp; //на какую сторону упал персонаж (живот/спина)

    #region IRagdoll Controler Contract
    public Transform GetHipsTransform() => hipsBone;
   

    public Vector3 GetHipsPosition() => hipsBone.position;
    public abstract void DisableRagdoll();
    public abstract void EnableRagdoll(Vector3 from, float force = 0);

    public bool IsKnockedOut { get; set; }

    public event Action KnockedOut;
    public event Action Recovered;
    public event Action RecoveredInInvalidArea;

    #endregion

    //protected void InvokeRecover() => Recovered?.Invoke(); 
    protected void InvokeInvalidRecover() => RecoveredInInvalidArea?.Invoke(); //обёртка для вызова в дочерних классах

    protected void Init(MonoBehaviour context, BaseHumanoidAnimatorController anim, Transform self)
    {
        this.context = context;
        this.self = self;
        this.col = self.GetComponent<Collider>();
        this.anim = anim;
        hipsBone = anim.Animator().GetBoneTransform(HumanBodyBones.Hips);
        hipsLocalForward = hipsBone.InverseTransformDirection(self.forward);
        //_chestBone = anim.Animator().GetBoneTransform(HumanBodyBones.Chest);
        hipsRb = hipsBone.GetComponent<Rigidbody>();

        InitBones();
        AddRigidbodies();

        SampleAnimationStartPose(AnimatorParameters.getUpClip, _faceupBoneTransforms);
        SampleAnimationStartPose(AnimatorParameters.getUpFromBellyClip, _facedownBoneTransforms);
        DisableRagdoll();
    }

    /// <summary>
    /// Initializes bone transform arrays for face-up, face-down, and ragdoll states using the child transforms of the
    /// hips bone.
    /// </summary>
    private void InitBones()
    {
        _bones = hipsBone.GetComponentsInChildren<Transform>();

        _faceupBoneTransforms = new CharacterBoneTransform[_bones.Length];
        _facedownBoneTransforms = new CharacterBoneTransform[_bones.Length];
        _ragdollBoneTransforms = new CharacterBoneTransform[_bones.Length];

        for (int i = 0; i < _bones.Length; i++)
        {
            _faceupBoneTransforms[i] = new CharacterBoneTransform();
            _facedownBoneTransforms[i] = new CharacterBoneTransform();
            _ragdollBoneTransforms[i] = new CharacterBoneTransform();
        }
    }

    /// <summary>
    /// Добавляет rigidbodies только на которых есть joints
    /// </summary>
    private void AddRigidbodies()
    {

        var joints = hipsBone.GetComponentsInChildren<Joint>();
        autoAnchoredJoints = joints.Where(j => j.autoConfigureConnectedAnchor).ToArray();

        rigidbodies.Add(hipsBone.GetComponent<Rigidbody>());

        rigidbodies.AddRange(joints
     .Select(j => j.GetComponent<Rigidbody>())
     .Where(rb => rb != null)
     .Distinct()
     .ToArray());
    }

    /// <summary>
    /// Активирует рагдолл и применяет силы
    /// </summary>
    /// <param name="force">сила</param>
    /// <param name="from">от какого направления</param>
    public void Knockout(Vector3 from, float force = 0)
    {
        ForceStop();
        IsKnockedOut = true;
        EnableRagdoll(from, force);
        recoveryCoroutine = context.StartCoroutine(Recover());
        KnockedOut?.Invoke();
    }

    /// <summary>
    /// Принудительно останавливает корутину подъёма
    /// </summary>
    public void ForceStop()
    {
        if (recoveryCoroutine == null) return;

        context.StopCoroutine(recoveryCoroutine);
        recoveryCoroutine = null;

    }

    /// <summary>
    /// Копирует локальное положение и вращение каждой кости в соответствующие элементы предоставленного массива.
    /// </summary>
    /// <param name="arr">Массив костей персонажа</param>
    protected void PopulateBoneTransforms(CharacterBoneTransform[] arr)
    {
        for (int i = 0; i < _bones.Length; i++)
        {
            arr[i].position = _bones[i].localPosition;
            arr[i].rotation = _bones[i].localRotation;
        }
    }

    /// <summary>
    /// Определяет начальную позу указанного анимационного клипа и заполняет предоставленный массив преобразованиями костей.
    /// </summary>
    /// <param name="clipName">название клипа</param>
    /// <param name="arr">Массив костей персонажа</param>
    protected void SampleAnimationStartPose(string clipName, CharacterBoneTransform[] arr)
    {
        Vector3 pos = self.position;
        Quaternion rot = self.rotation;

        var clip = anim.Animator().runtimeAnimatorController.animationClips
            .FirstOrDefault(c => c.name == clipName);

        clip.SampleAnimation(self.gameObject, 0);
        PopulateBoneTransforms(arr);

        self.position = pos;
        self.rotation = rot;
    }

    #region Aligning Transform

    /// <summary>
    /// Выравнивает вращение персонажа в соответствии с горизонтальным направлением бедер, 
    /// сохраняя при этом исходное положение и вращение бедер.
    /// </summary>
    protected void AlignRotationToHips()
    {
        Vector3 originalHipsPosition = hipsBone.position;
        Quaternion originalHipsRotation = hipsBone.rotation;

        Vector3 desiredDirection = hipsBone.up;

        if (isFacingUp)
        {
            desiredDirection *= -1;
        }

        desiredDirection.y = 0;
        desiredDirection.Normalize();

        Quaternion fromToRotation = Quaternion.FromToRotation(self.forward, desiredDirection);
        self.rotation *= fromToRotation;

        hipsBone.position = originalHipsPosition;
        hipsBone.rotation = originalHipsRotation;
    }

    /// <summary>
    /// Выравнивает положение объекта в соответствии с тазовой костью, корректируя его с учетом вращения и уровня земли.
    /// </summary>

    protected void AlignPositionToHips()
    {
        Vector3 originalHipsPosition = hipsBone.position;
        self.position = hipsBone.position;

        Vector3 positionOffset = GetStandUpBoneTransforms()[0].position;
        positionOffset.y = 0;
        positionOffset = self.rotation * positionOffset;
        self.position -= positionOffset;

        if (Physics.Raycast(self.position, Vector3.down, out RaycastHit hitInfo))
        {
            self.position = new Vector3(self.position.x, hitInfo.point.y, self.position.z);
        }

        hipsBone.position = originalHipsPosition;
    }

    #endregion

    /// <summary>
    /// Возвращает массив костей в зависимости от направления тела
    /// </summary>
    /// <returns></returns>
    protected CharacterBoneTransform[] GetStandUpBoneTransforms()
    {
        return isFacingUp ? _faceupBoneTransforms : _facedownBoneTransforms;
    }

    #region Rigidbody Force

    /// <summary>
    /// Применяет силу по отношению к рагдолу
    /// </summary>
    /// <param name="force">сила</param>
    /// <param name="from">от какого источника</param>
    protected void ApplyImpulseFromSource(float force, Vector3 from)
    {
        Vector3 direction = (hipsBone.position - from).normalized;

        direction.y = Mathf.Max(direction.y, 0.2f);
        direction.Normalize();

      
        hipsRb.AddForce(direction * force, ForceMode.Impulse);
    }

    #endregion

    protected void UpdateJointAnchors()
    {
        Physics.SyncTransforms();

        foreach (var joint in autoAnchoredJoints)
        {
            if (joint.connectedBody == null)
                continue;

            // Сохраняем точку крепления текущей позы на время работы физики.
            joint.autoConfigureConnectedAnchor = false;
            joint.connectedAnchor = joint.connectedBody.transform.InverseTransformPoint(
                joint.transform.TransformPoint(joint.anchor));
        }
    }

    protected void DisableRagdollPhysics()
    {
        foreach (var rb in rigidbodies)
        {
            rb.GetComponent<Collider>().enabled = false;
            rb.isKinematic = true;
            rb.useGravity = false;
        }

        foreach (var joint in autoAnchoredJoints)
            joint.autoConfigureConnectedAnchor = true;
    }

    public bool IsBonesMoving(float threshold=0.25f)
    {
        var isMoving = hipsRb.linearVelocity.sqrMagnitude > threshold;
        //Debug.Log("bones moving: " + isMoving); 
        return isMoving;
    }

    public IEnumerator Recover()
    {
       
        // 1. Ждём минимальное время, чтобы ragdoll успел распасться
        yield return new WaitForSeconds(0.5f);

        // 2. Ждём полной остановки 
        bool moving = true;
        while (moving)
        {
            moving = IsBonesMoving();
            yield return null;
        }

        


        yield return new WaitForSeconds(3f); //искуственная задержка
        DisableRagdollPhysics();
        CheckFaceUp();
        AlignRotationToHips();
        AlignPositionToHips();

        PopulateBoneTransforms(_ragdollBoneTransforms);

        // 4. Блендим к анимации
        float timer = 0f;

        CharacterBoneTransform[] standUpBoneTransforms = GetStandUpBoneTransforms();

        while (timer < blendDuration)
        {
            timer += Time.deltaTime;
            float t = Mathf.Clamp01(timer / blendDuration);

            for (int boneIndex = 0; boneIndex < _bones.Length; boneIndex++)
            {
                _bones[boneIndex].localPosition = Vector3.Lerp(
                _ragdollBoneTransforms[boneIndex].position,
                standUpBoneTransforms[boneIndex].position, t
                );

                _bones[boneIndex].localRotation = Quaternion.Lerp(
                    _ragdollBoneTransforms[boneIndex].rotation,
                    standUpBoneTransforms[boneIndex].rotation,
                    t);
            }

            yield return null;
        }


        DisableRagdoll();

        string animName = isFacingUp ? AnimatorParameters.getUpClip : AnimatorParameters.getUpFromBellyClip;
        anim.PlayClipImmidiate(animName);

        // ждём конца анимации
        yield return AnimatorUtils.WaitForAnimationEnd(anim.Animator(), animName, AnimatorParameters.damageLayer);

        IsKnockedOut = false;
        recoveryCoroutine = null;
        Recovered?.Invoke();

    }

    private void CheckFaceUp()
    {
        Vector3 bodyForward = hipsBone.TransformDirection(hipsLocalForward);
        isFacingUp = Vector3.Dot(bodyForward, Vector3.up) > 0f;
    }



}
