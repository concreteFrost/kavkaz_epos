using System.Collections;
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

    [SerializeField] bool startWithDelay = true; // чтобы похожие звуки не сливались

    private EventInstance ambienceInstance;

    // private float GetActualSoundRadius() => soundRadius;


    // //только для теста
    // private void Update()
    // {
    //     AudioEventPlayer.SetParameter(ambienceInstance, "SoundDistance", GetActualSoundRadius());
    // }

    private void StartAmbienceSound()
    {
        if (startWithDelay)
        {
            float delay = Random.Range(0, 0.3f);
            StartCoroutine(DelayStartCoroutine(delay));
            return;
        }
        ambienceInstance = AudioEventPlayer.Play3D(
          ev_ambience, gameObject);
    }

    private void OnEnable()
    {
        StartAmbienceSound();
    }


    private void OnDisable()
    {
        StopAllCoroutines();
        AudioEventPlayer.StopAndRelease(ambienceInstance, true);
        ambienceInstance = default;
    }

    private void OnDrawGizmos()
    {
        GizmoDrawer.DrawWithSphere(gizmoColor, transform, gizmoText, soundRadius, fontSize);
    }

    IEnumerator DelayStartCoroutine(float delay)
    {
        yield return new WaitForSeconds(delay);
        ambienceInstance = AudioEventPlayer.Play3D(
         ev_ambience, gameObject);

    }
}