using UnityEngine;

public class AreaExit : MonoBehaviour
{
    [SerializeField] private string sceneToLoad;
    [SerializeField] private string sceneTransitionName;

    private void OnTriggerEnter2D(Collider2D other)
    {
        var player = BaseCharacter.PlayerInstance;
        if (player == null || other.GetComponentInParent<BaseCharacter>() != player ||
            player.characterState != CharacterState.Exploration) return;
        if (GameManager.Instance != null && GameManager.Instance.currentState == GameState.Battle) return;
        if (SceneManagement.Instance != null)
            SceneManagement.Instance.BeginTransition(sceneToLoad, sceneTransitionName);
    }
}