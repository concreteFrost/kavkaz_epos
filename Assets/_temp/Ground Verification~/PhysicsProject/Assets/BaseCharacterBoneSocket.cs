using UnityEngine;

public abstract class BaseCharacterBoneSocket : MonoBehaviour
{
    public abstract Transform GetEyesSocket { get; }

    protected void BindSocket(Transform socketTransform, Transform bone, Vector3 localPosition, Vector3 localRotation)
    {
        if (socketTransform == null || bone == null) return;

        socketTransform.SetParent(bone);
        socketTransform.localPosition = localPosition;
        socketTransform.localEulerAngles = localRotation;
    }
}
