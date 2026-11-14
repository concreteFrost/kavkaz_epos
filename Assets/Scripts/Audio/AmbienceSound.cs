using FMOD.Studio;
using FMODUnity;
using UnityEngine;

public class AmbienceSound : MonoBehaviour
{
    [SerializeField] EventReference ev_ambience;
    [SerializeField] float soundRadius;

    [SerializeField] Color gizmoColor;
    [SerializeField] string gizmoText;
    [SerializeField] int fontSize = 18;

    private EventInstance ambienceInstance;

    private float GetActualSoundRadius() => soundRadius;


    //только для теста
    // private void Update()
    // {
    //     AudioEventPlayer.SetParameter(ambienceInstance, "SoundDistance", GetActualSoundRadius());
    // }

    private void OnEnable()
    {
        ambienceInstance = AudioEventPlayer.Play3D(
            ev_ambience, gameObject, "SoundDistance", GetActualSoundRadius());
    }

    private void OnDisable()
    {
        AudioEventPlayer.StopAndRelease(ambienceInstance, true);
        ambienceInstance = default;
    }

    private void OnDrawGizmos()
    {
        GizmoDrawer.DrawWithSphere(gizmoColor, transform, gizmoText, soundRadius, fontSize);
    }
}