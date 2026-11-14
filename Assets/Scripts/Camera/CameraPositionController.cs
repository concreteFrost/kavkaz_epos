using System;
using Unity.Cinemachine;
using UnityEngine;

public class CameraPositionController : MonoBehaviour
{
    PlayerManager manager;
    [SerializeField] CinemachineCamera cam;
    [SerializeField] Transform lookAt;


    public void SetFollowTarget()
    {
        manager = GameRunner.Instance != null ? GameRunner.Instance.Player : null;
        if (manager == null || cam == null)
            return;

        var services = manager.serviceLocator;
       
        cam.Follow = services.transform;
        cam.LookAt = lookAt;
        services.input.SetMovementReference(cam.transform);
        cam.gameObject.SetActive(true);
    }

    public void ResetFollowTarget()
    {
        if (cam == null)
            return;

        if (manager != null)
            manager.serviceLocator.input.ClearMovementReference(cam.transform);

        cam.Follow = null;
        cam.LookAt = null;
        cam.gameObject.SetActive(false);
    }

}
