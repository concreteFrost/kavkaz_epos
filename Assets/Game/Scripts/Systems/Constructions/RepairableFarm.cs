using System.Collections.Generic;
using System.Linq;

public class RepairableFarm : RepairableConstruction
{
    public List<AnimalFriendlyServiceLocator> animals;

    public override void Init()
    {
        animals = GetComponentsInChildren<AnimalFriendlyServiceLocator>().ToList();
        base.Init();
    }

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