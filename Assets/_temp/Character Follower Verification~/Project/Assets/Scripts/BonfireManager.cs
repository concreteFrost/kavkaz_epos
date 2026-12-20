using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public class BonfireManager : MonoBehaviour
{

    public List<Bonfire> bonfires = new List<Bonfire>();

    public static Action BonfireStatesUpdated; // ��� ���������� levelInfoUI
    public static Action TravelStarted;
    string biomName;

    public void Init(string biomName)
    {
        bonfires.Clear();
        bonfires = GetComponentsInChildren<Bonfire>().ToList();

        foreach (var item in bonfires)
        {
            item.Init();

            if (item.isDiscovered)
                item.DiscoverBonfire();
        }

        BonfireStatesUpdated?.Invoke();
        this.biomName = biomName;

    }

    /// <summary>Показывает причину запрета перемещения во время сопровождения.</summary>
    public static bool CanFastTravel()
    {
        if (!BaseCharacterFollower.HasActiveFollowers) return true;
        Bonfire.BonfireMessage?.Invoke("Быстрое перемещение недоступно во время сопровождения");
        return false;
    }

    public void FastTravel(string bonfireId)
    {
        if (!CanFastTravel()) return;
        var match = bonfires.Find((x) => x.id == bonfireId);

        if (match != null && SceneTransitionManager.CanLoadScene(biomName))
        {

            SceneTransitionManager.Instance.TravelToLevel(biomName, match.GetRespawnPosition());
            TravelStarted?.Invoke();
            //GameStateManager.GameStateChanged?.Invoke(GameState.Game);
        }
    }

    public List<BonfireState> SaveBonfireStates()
    {
        List<BonfireState> states = new List<BonfireState>();

        foreach (var bonfire in bonfires)
        {
            var state = new BonfireState()
            {
                isDiscovered = bonfire.isDiscovered,
                bonfireId = bonfire.id,
            };

            states.Add(state);
        }

        return states;
    }

    public void LoadBonfireDatas(LevelState state)
    {
        var bonfireDatas = state.bonfireStates;

        foreach (var data in bonfireDatas)
        {
            var match = bonfires.Find((x) => x.id == data.bonfireId);

            if (match)
            {
                match.LoadData(data);
            }
        }

        BonfireStatesUpdated?.Invoke();

    }

    public List<Bonfire> GetDiscoveredBonfires()
    {
        return bonfires.FindAll((x) => x.isDiscovered == true);
    }
}
