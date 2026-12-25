using UnityEngine;
using UnityEngine.SceneManagement;

public class SceneManagement : Singleton<SceneManagement>
{
    public string sceneTransitionName {get; private set;}

    protected override void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        transform.SetParent(null, true);
        base.Awake();
    }

    private void OnEnable() => SceneManager.sceneLoaded += OnSceneLoaded;
    private void OnDisable() => SceneManager.sceneLoaded -= OnSceneLoaded;

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (Instance != this || mode != LoadSceneMode.Single || string.IsNullOrEmpty(sceneTransitionName)) return;
        // Una entrada puede estar dentro de una puerta desactivada. Se usa su posición
        // al regresar sin activar la puerta ni sus otros componentes.
        foreach (var entrance in FindObjectsByType<AreaEntrance>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            if (entrance.gameObject.scene == scene && !entrance.isActiveAndEnabled && entrance.Matches(sceneTransitionName))
            {
                entrance.PlacePlayer();
                break;
            }
    }

    public void SetTrancitionName(string sceneTransitionName) {
        this.sceneTransitionName = sceneTransitionName;
    }
}
