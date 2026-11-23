
using UnityEngine;
using System.Collections.Generic;

public class RepairableFarm : RepairableConstruction
{
    public List<AnimalServiceLocator> animals;

    public override void Break()
    {
        base.Break();

        foreach (var a in animals)
        {
            a.gameObject.SetActive(false);
        }
    }

    public override void Repair()
    {
        base.Repair();

        foreach (var a in animals)
        {
            a.gameObject.SetActive(true);
            a.Init();
        }
    }
}