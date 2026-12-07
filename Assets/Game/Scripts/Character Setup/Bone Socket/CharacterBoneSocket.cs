using UnityEngine;

[System.Serializable]
public class BoneSocket
{
    public Transform socketTransform;
    public HumanBodyBones bone;
    public Vector3 localPosition;
    public Vector3 localRotation;   

}

public class CharacterBoneSocket : BaseCharacterBoneSocket
{
    private Animator anim;

    [SerializeField] BoneSocket weaponSocket;
    [SerializeField] BoneSocket shieldSocket;
    [SerializeField] BoneSocket rightMeleeSocket;
    [SerializeField] BoneSocket leftMeleeSocket;
    [SerializeField] BoneSocket spellCastSocket;
    [SerializeField] BoneSocket eyesSocket;

    

    public void Init(Animator anim)
    {
        this.anim = anim;   

        BindSocket(weaponSocket);
        BindSocket(shieldSocket);
        BindSocket(rightMeleeSocket);
        BindSocket(leftMeleeSocket);
        BindSocket(spellCastSocket);
        BindSocket(eyesSocket);

    }

    private void BindSocket(BoneSocket socket)
    {
        if (socket == null || socket.socketTransform == null) return;

        Transform bone = anim.GetBoneTransform(socket.bone);
        
        BindSocket(socket.socketTransform, bone, socket.localPosition, socket.localRotation);

    }

    public Transform GetWeaponHolder => weaponSocket.socketTransform;
    public Transform GetShieldHolder => shieldSocket.socketTransform;   
    public Transform GetRightMeleeSocket => rightMeleeSocket.socketTransform;
    public Transform GetLeftMeleeSocket => leftMeleeSocket.socketTransform;
    public Transform GetSpellCastSocket => spellCastSocket.socketTransform;
    public override Transform GetEyesSocket => eyesSocket.socketTransform;

  
}
