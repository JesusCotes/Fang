using UnityEngine;

public class PositioningTestStations : MonoBehaviour
{
    public BaseCharacter enemy;
    public Vector2[] playerStarts;
    public Vector2[] enemyStarts;
    public string[] stationNames;
    public bool enableStationControls = true;
    private int station;
    private bool initialized;

    private void Update()
    {
        var player = BaseCharacter.PlayerInstance;
        if (player == null || enemy == null || player.characterState != CharacterState.Exploration ||
            GameManager.Instance == null || GameManager.Instance.currentState != GameState.Exploration) return;
        if (!initialized) { initialized = true; ResetStation(0); }
        if (!enableStationControls) return;
        for (int i = 0; i < Mathf.Min(5, playerStarts.Length); i++)
            if (Input.GetKeyDown((KeyCode)((int)KeyCode.Alpha1 + i))) ResetStation(i);
        if (Input.GetKeyDown(KeyCode.R)) ResetStation(station);
    }

    private void ResetStation(int index)
    {
        var player = BaseCharacter.PlayerInstance;
        if (player == null || index >= enemyStarts.Length) return;
        station = index;
        enemy.characterState = CharacterState.Exploration;
        enemy.gameObject.SetActive(true);
        enemy.InitCharacter();
        player.currentHealth = player.characterData.maxHealth;
        player.currentMana = player.characterData.maxMana;
        Vector3 previousPosition = player.transform.position;
        player.transform.position = new Vector3(playerStarts[index].x, playerStarts[index].y, player.transform.position.z);
        player.rb.position = playerStarts[index];
        player.rb.linearVelocity = Vector2.zero;
        if (enemy.agent != null && enemy.agent.isActiveAndEnabled && enemy.agent.isOnNavMesh)
            enemy.agent.Warp(new Vector3(enemyStarts[index].x, enemyStarts[index].y, enemy.transform.position.z));
        else enemy.transform.position = new Vector3(enemyStarts[index].x, enemyStarts[index].y, enemy.transform.position.z);
        Physics2D.SyncTransforms();
        CameraController.Instance?.SetPlayerCameraFollow();
        var camera = FindAnyObjectByType<Unity.Cinemachine.CinemachineCamera>();
        if (camera != null) camera.OnTargetObjectWarped(player.transform, player.transform.position - previousPosition);
        PartyWorld.Current?.HandleLeaderWarp();
    }

    private void OnGUI()
    {
        if (!enableStationControls || stationNames == null || station >= stationNames.Length) return;
        GUI.Box(new Rect(12, 12, 335, 52), "Prueba de posicionamiento\n" + stationNames[station] + "  |  1–5 zonas · R reiniciar");
    }
}
