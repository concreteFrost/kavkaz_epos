using System.Collections.Generic;
using System.Linq;
using UnityEngine;


public class RepairableConstructionsManager : MonoBehaviour
{
    public List<RepairableConstruction> constructions = new List<RepairableConstruction>();
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    public void Init()
    {
        constructions = FindObjectsByType<RepairableConstruction>(FindObjectsSortMode.None).ToList();

        foreach (var construction in constructions)
        {
            construction.Init();
        }

    }
}
