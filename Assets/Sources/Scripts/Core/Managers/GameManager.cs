using UnityEngine;

public enum GameState
{
    Exploration, // Navegación libre
    Battle,      // Modo combate
    Dialogue,    // Hablando con NPCs
    Menu,        // Inventario
    Paused       // Estado de pausa (tiempo detenido)
}

public class GameManager : Singleton<GameManager>
{
    [Header("Estado del Juego")]
    public GameState currentState;

    protected override void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        // BattleManager comparte este objeto. Ambos acompañan al jugador entre mapas.
        transform.SetParent(null, true);
        base.Awake();
    }

    private void Start()
    {
        ChangeState(SaveService.IsLoading ? GameState.Menu : GameState.Exploration);
    }

    public void ChangeState(GameState newState) => ChangeState(newState, true);

    public void ChangeState(GameState newState, bool followPlayer)
    {
        currentState = newState;
        
        switch (currentState)
        {
            case GameState.Exploration:
                Time.timeScale = 1f;
                // La cámara vuelve a seguir solo al jugador
                if (followPlayer && CameraController.Instance != null) CameraController.Instance.SetPlayerCameraFollow();
                break;
            case GameState.Battle:
                // Aquí podrías pausar el movimiento del jugador
                break;
            case GameState.Paused:
                Time.timeScale = 0f;
                break;
        }
        Debug.Log($"Estado del juego cambiado a: {newState}");
    }

    // Método puente para iniciar el combate desde el EnemyAI
    public void EnterBattle(BaseCharacter enemy) // Ahora acepta BaseCharacter
    {
        if (SaveService.IsLoading || currentState != GameState.Exploration || BattleManager.Instance == null ||
            !BattleManager.Instance.CanStartBattle(enemy)) return;
        
        ChangeState(GameState.Battle);
        
        // Enviar datos al BattleManager para iniciar la lógica
        BattleManager.Instance.SetupBattle(enemy); 
    }
}
