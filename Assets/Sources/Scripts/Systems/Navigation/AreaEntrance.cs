using UnityEngine;

public class AreaEntrance : MonoBehaviour
{
    [SerializeField] private string transitionName;

    public bool Matches(string name) => !string.IsNullOrEmpty(name) && transitionName == name;

    public void PlacePlayer()
    {
        var player = BaseCharacter.PlayerInstance;
        if (player == null) return;
        Vector3 previousPosition = player.transform.position;
        player.transform.position = transform.position;
        if (player.rb != null)
        {
            player.rb.position = transform.position;
            player.rb.linearVelocity = Vector2.zero;
        }
        Physics2D.SyncTransforms();
        if (CameraController.Instance != null) CameraController.Instance.SnapToPlayer(player.transform.position - previousPosition);
        PartyWorld.Current?.HandleLeaderWarp();
    }
}