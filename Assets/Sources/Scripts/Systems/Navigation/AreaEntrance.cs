using UnityEngine;

public class AreaEntrance : MonoBehaviour
{
    [SerializeField]
    private string transitionName;

    public bool Matches(string name) => !string.IsNullOrEmpty(name) && transitionName == name;

    public void PlacePlayer()
    {
        var player = BaseCharacter.PlayerInstance;
        if (player != null)
        {
            player.transform.position = transform.position;
            if (player.rb != null) player.rb.position = transform.position;
        }
        if (CameraController.Instance != null) CameraController.Instance.SetPlayerCameraFollow();
        if (UIFade.Instance != null) UIFade.Instance.FadeToClear();
    }
    
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start() {
        if (SceneManagement.Instance != null && Matches(SceneManagement.Instance.sceneTransitionName))
            PlacePlayer();
    }
}
