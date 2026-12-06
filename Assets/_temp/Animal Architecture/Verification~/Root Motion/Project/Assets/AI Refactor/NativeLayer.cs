using UnityEngine;
public class NativeLayer : MonoBehaviour, IAnimationLayerController
{
    public void FinishLayer(int layer) => GetComponent<Animator>().SetLayerWeight(layer, 0f);
}
