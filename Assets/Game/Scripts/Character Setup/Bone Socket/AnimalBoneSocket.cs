using UnityEngine;

[System.Serializable]
public class AnimalSocket
{
    [Tooltip("Объект сокета, который будет перенесён к кости при инициализации.")]
    public Transform socketTransform;
    [Tooltip("Кость животного, к которой привязывается сокет.")]
    public Transform bone;
    [Tooltip("Локальное смещение относительно кости.")]
    public Vector3 localPosition;
    [Tooltip("Локальный поворот относительно кости.")]
    public Vector3 localRotation;
}

public class AnimalBoneSocket : BaseCharacterBoneSocket
{
    [SerializeField, Tooltip("Точка глаз для обнаружения целей.")]
    private AnimalSocket eyesSocket;
    [SerializeField, Tooltip("Остальные точки привязки: коллайдеры атак, точки вылета и другие сокеты.")]
    private AnimalSocket[] sockets;

    public override Transform GetEyesSocket => eyesSocket?.socketTransform;

    public void Init()
    {
        BindSocket(eyesSocket);
        if (sockets == null) return;

        foreach (var socket in sockets)
            BindSocket(socket);
    }

    private void BindSocket(AnimalSocket socket)
    {
        if (socket == null) return;
        BindSocket(socket.socketTransform, socket.bone, socket.localPosition, socket.localRotation);
    }
}
