using System;
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

public class SceneTransitionManager : MonoBehaviour
{
    public static SceneTransitionManager Instance;
    public static Action<float> TransitionStarted;
    public static Action<float> TransitionFinished;
    public static Action NewGameStarted;
    public static Action<string, Vector3?, SpawnPositionSO> SceneLoadedAfterTravel;
    public static Action<SaveGameData> SaveLoaded;
    public static Action GameSaved;
    public static Action MenuLoaded;
    public static Action LevelLoaded;

    private float transitionTime = 2f;

    Coroutine loadGameCoroutine;

    string MAIN_MENU_SCENE = "MainMenu";

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            //DontDestroyOnLoad(gameObject);
        }
        else
        {
            Destroy(gameObject);
        }
    }

    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.F5)) SaveGame();
        if (Input.GetKeyDown(KeyCode.F6)) LoadGame();
    }

    public void MenuEnter()
    {
        MenuLoaded?.Invoke();
    }

    public void StartNewGame(string sceneName)
    {
        StartCoroutine(TransitionToScene(sceneName, () =>
        {
            NewGameStarted?.Invoke();
        }, GameState.Game));
    }

    public void LoadMainMenu()
    {
        StartCoroutine(TransitionToScene(MAIN_MENU_SCENE, () =>
        {
            MenuLoaded?.Invoke();
        }, GameState.Menu));
    }

    public void SaveGame()
    {
        if (BossArenaController.IsBattleActive) return;

        GameSaved?.Invoke();
    }

    public void LoadGame()
    {
        if (BossArenaController.IsBattleActive) return;

        if (loadGameCoroutine == null)
        {
            loadGameCoroutine = StartCoroutine(LoadGameCoroutine());
        }

    }

    /// <summary>Переносит игрока на уровень в точные координаты.</summary>
    public void TravelToLevel(string sceneName, Vector3 position) => Travel(sceneName, position, null);

    /// <summary>Переносит игрока на уровень в точку появления; без ключа — в точку по умолчанию.</summary>
    public void TravelToLevel(string sceneName, SpawnPositionSO spawnPosition) => Travel(sceneName, null, spawnPosition);

    private void Travel(string sceneName, Vector3? exactPosition, SpawnPositionSO spawnPosition)
    {

        StartCoroutine(TransitionToScene(sceneName, () =>
        {
            SceneLoadedAfterTravel?.Invoke(sceneName, exactPosition, spawnPosition);
        }, GameState.Game));
    }


    private IEnumerator LoadGameCoroutine()
    {
        SaveGameData data = SaveLoadSystem.LoadGameData();

        yield return TransitionToScene(data.currentLevelName, () =>
        {
            SaveLoaded?.Invoke(data);
        }, GameState.Game);

        loadGameCoroutine = null;

    }


    public static bool CanLoadScene(string sceneName)
    {
        return !string.IsNullOrWhiteSpace(sceneName) && Application.CanStreamedLevelBeLoaded(sceneName);
    }


    private IEnumerator TransitionToScene(string sceneName, Action onLoaded, GameState state)
    {
        if (!CanLoadScene(sceneName))
        {
            Debug.LogWarning($"Переход отменён: сцена «{sceneName}» недоступна для загрузки.", this);
            yield break;
        }

        ProjectilePoolManager.Instance?.BeginLoading();
        GameStateManager.Instance.SetState(GameState.Transition);

        TransitionStarted?.Invoke(transitionTime);
        yield return new WaitForSeconds(transitionTime);

        AsyncOperation asyncLoad = SceneManager.LoadSceneAsync(sceneName);
        asyncLoad.allowSceneActivation = false;

        while (!asyncLoad.isDone)
        {
            if (asyncLoad.progress >= 0.9f)
                asyncLoad.allowSceneActivation = true;

            yield return null;
        }

        ProjectilePoolManager.Instance?.EndLoading();
        onLoaded?.Invoke();
        //yield return new WaitForSeconds(transitionTime);
        TransitionFinished?.Invoke(transitionTime);
        yield return new WaitForSeconds(transitionTime);



        GameStateManager.Instance.SetState(state);


    }
}
