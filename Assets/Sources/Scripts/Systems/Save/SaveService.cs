using System;
using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.SceneManagement;

// Un único punto de entrada para guardar y recuperar la sesión.
public class SaveService : MonoBehaviour
{
    private static SaveService instance;
    public static bool IsLoading { get; private set; }
    public static bool HasSave => File.Exists(SavePath);
#if UNITY_EDITOR
    private static bool testSlot;
    private static string isolatedTestId;
    public static void SetTestSlot(bool enabled)
    {
        if (IsLoading) return;
        testSlot = enabled;
        isolatedTestId = null;
    }
    // Cada prueba obtiene un archivo temporal nuevo y conserva los guardados existentes.
    public static bool BeginIsolatedTestSlot()
    {
        if (IsLoading) return false;
        isolatedTestId = Guid.NewGuid().ToString("N");
        testSlot = true;
        return true;
    }
    private static void TraceLoad(string stage, bool reset = false)
    {
        try
        {
            string path = Path.Combine(Application.temporaryCachePath, "fang-load-trace.txt");
            string line = DateTime.UtcNow.ToString("O") + " frame=" + Time.frameCount + " " + stage + Environment.NewLine;
            if (reset) File.WriteAllText(path, line);
            else File.AppendAllText(path, line);
        }
        catch (Exception) { /* El diagnóstico no debe impedir la carga. */ }
    }
#else
    private static void TraceLoad(string stage, bool reset = false) { }
#endif
    [System.Diagnostics.Conditional("UNITY_EDITOR")]
    public static void TraceSceneStep(string stage)
    {
        if (IsLoading) TraceLoad(stage);
    }
    private static void TraceSceneLoaded(Scene scene, LoadSceneMode mode) =>
        TraceLoad("event sceneLoaded " + scene.path + " mode=" + mode);
    private static void TraceSceneUnloaded(Scene scene) =>
        TraceLoad("event sceneUnloaded " + scene.path);
    private static void TraceOperationCompleted(AsyncOperation operation) =>
        TraceLoad("event operation.completed isDone=" + operation.isDone);
    private static string SavePath
    {
        get
        {
#if UNITY_EDITOR
            if (testSlot) return Path.Combine(Application.temporaryCachePath,
                isolatedTestId == null ? "fang-save-test.json" : "fang-save-test-" + isolatedTestId + ".json");
#endif
            return Path.Combine(Application.persistentDataPath, "fang-save.json");
        }
    }
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetSession()
    {
        instance = null;
        IsLoading = false;
#if UNITY_EDITOR
        testSlot = false;
        isolatedTestId = null;
#endif
    }
    private static SaveService Ensure()
    {
        if (instance != null) return instance;
        var go = new GameObject("Save Service");
        DontDestroyOnLoad(go);
        instance = go.AddComponent<SaveService>();
        return instance;
    }

    public static bool SaveCheckpoint()
    {
        var player = BaseCharacter.PlayerInstance;
        if (IsLoading || player == null || player.characterData == null ||
            GameManager.Instance == null || GameManager.Instance.currentState != GameState.Exploration ||
            (SceneManagement.Instance != null && SceneManagement.Instance.IsTransitioning)) return false;
        TraceLoad("save: start", true);
        try
        {
            var catalog = SaveCatalog.Instance;
            if (catalog == null) throw new InvalidOperationException("Falta el catálogo de guardado.");
            var data = new SaveGameData {
                scenePath = SceneManager.GetActiveScene().path,
                playerPosition = player.transform.position,
                player = SaveSerialization.Character(player, catalog)
            };
            if (string.IsNullOrEmpty(data.scenePath)) throw new InvalidOperationException("La escena no está guardada.");
            if (SceneUtility.GetBuildIndexByScenePath(data.scenePath) < 0)
            {
                JournalNotice.Show("Incluye esta escena en Build Profiles para guardar la partida.");
                return false;
            }
            PartyRoster.Capture(data, catalog);
            ExplorationInventory.Capture(data, catalog);
            NarrativeProgress.Capture(data);
            QuestJournal.Capture(data);
            data.defeatedEnemies = EnemyCombatTrigger.CaptureDefeated();
            TraceLoad("save: before world capture");
            WorldSaveState.Capture(data);
            TraceLoad("save: world captured");
            string path = SavePath;
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            string temp = path + ".tmp";
            File.WriteAllText(temp, JsonUtility.ToJson(data, true));
            if (File.Exists(path))
            {
                try { File.Replace(temp, path, path + ".bak"); }
                catch (PlatformNotSupportedException)
                {
                    File.Copy(path, path + ".bak", true);
                    File.Copy(temp, path, true);
                    File.Delete(temp);
                }
            }
            else File.Move(temp, path);
            TraceLoad("save: completed");
            JournalNotice.Show("Partida guardada.");
            return true;
        }
        catch (Exception ex)
        {
            Debug.LogError("No se pudo guardar la partida: " + ex.Message);
            JournalNotice.Show("No se pudo guardar la partida.");
            return false;
        }
    }

    public static bool LoadLast()
    {
        if (IsLoading || (SceneManagement.Instance != null && SceneManagement.Instance.IsTransitioning)) return false;
        TraceLoad("load: validate", true);
        SaveGameData data;
        SaveCatalog catalog;
        try
        {
            if (!File.Exists(SavePath)) { JournalNotice.Show("No hay una partida guardada."); return false; }
            data = JsonUtility.FromJson<SaveGameData>(File.ReadAllText(SavePath));
            catalog = SaveCatalog.Instance;
            if (data == null || data.version != 1 || catalog == null || data.player == null ||
                catalog.Resolve<CharacterData>(data.player.characterId) == null ||
                string.IsNullOrEmpty(data.scenePath))
                throw new InvalidDataException("El archivo de guardado no es compatible.");
            if (catalog.PlayerPrefab(catalog.Resolve<CharacterData>(data.player.characterId)) == null)
                throw new InvalidDataException("Falta el prefab del jugador en el catálogo.");
            ValidateItems(data.player, catalog);
            if (data.companions != null) foreach (var companion in data.companions)
            {
                var prefab = catalog.Resolve<GameObject>(companion.characterId);
                if (prefab == null || prefab.GetComponent<BaseCharacter>()?.characterData == null)
                    throw new InvalidDataException("Falta un aliado en el catálogo.");
                ValidateItems(companion, catalog);
            }
            if (data.explorationItems != null) foreach (var item in data.explorationItems)
                if (catalog.Resolve<WorldItemDefinition>(item.key) == null)
                    throw new InvalidDataException("Falta un objeto de exploración en el catálogo.");
            if (SceneUtility.GetBuildIndexByScenePath(data.scenePath) < 0)
                throw new InvalidDataException("La escena guardada debe estar incluida en las escenas de la build.");
        }
        catch (Exception ex)
        {
            Debug.LogError("No se pudo cargar la partida: " + ex.Message);
            JournalNotice.Show("No se pudo cargar la partida.");
            return false;
        }
        IsLoading = true;
        TraceLoad("load: validation completed");
        Ensure().StartCoroutine(LoadRoutine(data, catalog));
        return true;
    }

    private static void ValidateItems(SaveVitals vitals, SaveCatalog catalog)
    {
        if (vitals.items == null) return;
        foreach (var item in vitals.items)
            if (catalog.Resolve<BattleItem>(item.key) == null)
                throw new InvalidDataException("Falta un objeto de combate en el catálogo.");
    }

    private static IEnumerator LoadRoutine(SaveGameData data, SaveCatalog catalog)
    {
        bool completed = false;
        try
        {
            // Sal de OnGUI o del callback del editor antes de modificar la escena.
            yield return null;
            Time.timeScale = 1;
            GameManager.Instance?.ChangeState(GameState.Menu, false);
            TraceLoad("before fade");
            if (UIFade.Instance != null)
            {
                UIFade.Instance.FadeToBlack();
                float deadline = Time.realtimeSinceStartup + 5f;
                while (UIFade.Instance != null && !UIFade.Instance.IsBlack)
                {
                    if (Time.realtimeSinceStartup > deadline)
                        throw new TimeoutException("La cortina de carga no terminó.");
                    yield return null;
                }
            }
            TraceLoad("after fade");
            TraceLoad("before battle cleanup");
            BattleManager.Instance?.PrepareForSaveLoad();
            TraceLoad("after battle cleanup");
            PartyWorld.Current?.ResetForLoad();
            TraceLoad("after party cleanup");
            PartyRoster.Restore(data, catalog);
            TraceLoad("after roster restore");
            ExplorationInventory.Restore(data, catalog);
            NarrativeProgress.Restore(data);
            QuestJournal.Restore(data);
            EnemyCombatTrigger.RestoreDefeated(data.defeatedEnemies);
            WorldSaveState.Restore(data);
            PuzzleSignalBus.ClearSignals();
            TraceLoad("after session restore");

            // Incluso sin cortina, inicia la operación desde el siguiente frame.
            yield return null;
            // La misma ruta de carga en el editor y en la build evita depender de
            // la recarga de escenas exclusiva del editor durante una corrutina.
            SceneManager.sceneLoaded += TraceSceneLoaded;
            SceneManager.sceneUnloaded += TraceSceneUnloaded;
            TraceLoad("before scene load");
            var operation = SceneManager.LoadSceneAsync(data.scenePath, LoadSceneMode.Single);
            TraceLoad("scene load returned");
            if (operation == null) throw new InvalidOperationException("No se pudo iniciar la carga de la escena.");
            operation.completed += TraceOperationCompleted;
            int lastBucket = -1;
            float nextHeartbeat = Time.realtimeSinceStartup + 2f;
            while (!operation.isDone)
            {
                int bucket = Mathf.FloorToInt(operation.progress * 10f);
                if (bucket != lastBucket || Time.realtimeSinceStartup >= nextHeartbeat)
                {
                    TraceLoad("waiting progress=" + operation.progress.ToString("F3") +
                        " allowSceneActivation=" + operation.allowSceneActivation);
                    lastBucket = bucket;
                    nextHeartbeat = Time.realtimeSinceStartup + 2f;
                }
                yield return null;
            }
            operation.completed -= TraceOperationCompleted;
            TraceLoad("scene loaded");
            // Start inicializa los componentes antes de aplicar los recursos guardados.
            yield return null;
            yield return null;
            WorldSaveState.ApplyScene(SceneManager.GetActiveScene());
            TraceLoad("after world restore");
            var player = BaseCharacter.PlayerInstance;
            if (player == null)
            {
                var prefab = catalog.PlayerPrefab(catalog.Resolve<CharacterData>(data.player.characterId));
                if (prefab != null) Instantiate(prefab.gameObject, data.playerPosition, Quaternion.identity);
                yield return null;
                yield return null;
                player = BaseCharacter.PlayerInstance;
            }
            if (player == null) throw new InvalidOperationException("No se pudo recuperar al jugador.");
            TraceLoad("before player restore");
            if (player != null)
            {
                Vector3 delta = data.playerPosition - player.transform.position;
                player.transform.position = data.playerPosition;
                if (player.rb != null)
                {
                    player.rb.position = data.playerPosition;
                    player.rb.linearVelocity = Vector2.zero;
                }
                player.characterState = CharacterState.Exploration;
                SaveSerialization.Apply(player, data.player, catalog);
                player.ResetDefeatAnimation();
                Physics2D.SyncTransforms();
                CameraController.Instance?.SnapToPlayer(delta);
                CameraController.Instance?.SetPlayerCameraFollow();
            }
            GameManager.Instance?.ChangeState(GameState.Exploration);
            if (PartyRoster.Members.Count > 0) PartyWorld.Ensure().ResumeAfterBattle();
            TraceLoad("after player and party restore");
            if (UIFade.Instance != null)
            {
                UIFade.Instance.FadeToClear();
                float deadline = Time.realtimeSinceStartup + 5f;
                while (UIFade.Instance != null && !UIFade.Instance.IsClear && Time.realtimeSinceStartup < deadline)
                    yield return null;
            }
            JournalNotice.Show("Partida cargada.");
            completed = true;
            TraceLoad("completed");
        }
        finally
        {
            SceneManager.sceneLoaded -= TraceSceneLoaded;
            SceneManager.sceneUnloaded -= TraceSceneUnloaded;
            IsLoading = false;
            if (!completed)
            {
                GameManager.Instance?.ChangeState(GameState.Exploration);
                UIFade.Instance?.FadeToClear();
                JournalNotice.Show("No se pudo completar la carga.");
            }
        }
    }
}
