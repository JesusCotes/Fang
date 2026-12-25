using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

public class SceneManagement : Singleton<SceneManagement>
{
    public string sceneTransitionName { get; private set; }
    public bool IsTransitioning { get; private set; }

    protected override void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        transform.SetParent(null, true);
        base.Awake();
    }

    private void OnEnable() => SceneManager.sceneLoaded += OnSceneLoaded;
    private void OnDisable() => SceneManager.sceneLoaded -= OnSceneLoaded;

    public void SetTrancitionName(string name) => sceneTransitionName = name;

    public void BeginTransition(string scene, string entrance)
    {
        if (IsTransitioning) return;
        if (string.IsNullOrEmpty(scene) || !Application.CanStreamedLevelBeLoaded(scene) || string.IsNullOrEmpty(entrance))
        {
            Debug.LogWarning($"Transición inválida: {scene} / {entrance}");
            return;
        }
        IsTransitioning = true;
        sceneTransitionName = entrance;
        StartCoroutine(LoadRoutine(scene));
    }

    private IEnumerator LoadRoutine(string scene)
    {
        if (UIFade.Instance != null)
        {
            UIFade.Instance.FadeToBlack();
            while (UIFade.Instance != null && !UIFade.Instance.IsBlack) yield return null;
        }
        PartyWorld.Current?.PrepareForSceneChange();
        SceneManager.LoadScene(scene);
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (Instance != this || mode != LoadSceneMode.Single || string.IsNullOrEmpty(sceneTransitionName)) return;
        StartCoroutine(CompleteTransition(scene));
    }

    private IEnumerator CompleteTransition(Scene scene)
    {
        // Deja que el jugador persistente o su punto de aparición se inicialicen.
        yield return null;
        AreaEntrance match = null;
        foreach (var entrance in FindObjectsByType<AreaEntrance>(FindObjectsInactive.Include))
        {
            if (entrance.gameObject.scene != scene || !entrance.Matches(sceneTransitionName)) continue;
            if (match != null) Debug.LogWarning($"Entrada duplicada: {sceneTransitionName} en {scene.name}");
            else match = entrance;
        }
        if (match != null && BaseCharacter.PlayerInstance != null) match.PlacePlayer();
        else Debug.LogWarning($"No se pudo colocar al jugador en {scene.name}: {sceneTransitionName}");
        sceneTransitionName = null;
        if (UIFade.Instance != null)
        {
            UIFade.Instance.FadeToClear();
            while (UIFade.Instance != null && !UIFade.Instance.IsClear) yield return null;
        }
        IsTransitioning = false;
    }
}