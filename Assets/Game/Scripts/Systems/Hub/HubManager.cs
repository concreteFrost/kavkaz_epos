using UnityEngine;

public class HubManager : MonoBehaviour
{

    [SerializeField] RepairableConstructionsManager constructionsManager;

    public void Init()
    {

        constructionsManager?.Init();

    }
}
