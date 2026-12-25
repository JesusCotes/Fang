using System.Collections;
using UnityEngine;
using UnityEngine.UI;

public class BattleLabEncounter : MonoBehaviour
{
    private enum Mode { Exploration, Positioning, Battle }

    [SerializeField] private Rigidbody2D player;
    [SerializeField] private Rigidbody2D enemy;
    [SerializeField] private CircleCollider2D playerCollider;
    [SerializeField] private CircleCollider2D enemyCollider;
    [SerializeField] private BattleLabTurns turns;
    [SerializeField] private Button returnButton;
    [SerializeField] private Camera sceneCamera;
    [SerializeField, Min(0.5f)] private float moveSpeed = 3f;
    [SerializeField, Min(0.5f)] private float encounterDistance = 1.4f;

    private Mode mode;
    private Vector2 input;
    private bool armed = true;
    private Coroutine positioning;
    private Vector3 mapCameraPosition;
    private float mapCameraSize;

    private void Start()
    {
        mapCameraPosition = sceneCamera.transform.position;
        mapCameraSize = sceneCamera.orthographicSize;
        EnterExploration();
    }

    private void OnEnable()
    {
        if (returnButton != null) returnButton.onClick.AddListener(EnterExploration);
    }

    private void OnDisable()
    {
        if (returnButton != null) returnButton.onClick.RemoveListener(EnterExploration);
    }

    private void Update()
    {
        if (mode != Mode.Exploration) return;
        float x = (Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow) ? 1f : 0f)
                - (Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow) ? 1f : 0f);
        float y = (Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow) ? 1f : 0f)
                - (Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow) ? 1f : 0f);
        input = Vector2.ClampMagnitude(new Vector2(x, y), 1f);

        float distance = Vector2.Distance(player.position, enemy.position);
        if (distance > encounterDistance + 0.35f) armed = true;
        if (armed && distance <= encounterDistance)
        {
            armed = false;
            mode = Mode.Positioning;
            input = Vector2.zero;
            player.linearVelocity = Vector2.zero;
            positioning = StartCoroutine(PositionEncounter());
        }
    }

    private void FixedUpdate()
    {
        if (mode == Mode.Exploration)
            player.MovePosition(player.position + input * moveSpeed * Time.fixedDeltaTime);
    }

    private IEnumerator PositionEncounter()
    {
        Vector2 a = player.position, b = enemy.position;
        BattlePositioning.TryFind(a, b, playerCollider, enemyCollider, out Vector2 targetA, out Vector2 targetB);
        Vector3 cameraStart = sceneCamera.transform.position;
        float sizeStart = sceneCamera.orthographicSize;
        Vector2 center = (targetA + targetB) * 0.5f;
        float sizeTarget = Mathf.Min(mapCameraSize, 4.8f);
        float maxX = Mathf.Max(0f, 10f - sizeTarget * sceneCamera.aspect);
        float maxY = Mathf.Max(0f, 5.625f - sizeTarget);
        Vector3 cameraTarget = new Vector3(Mathf.Clamp(center.x, -maxX, maxX),
            Mathf.Clamp(center.y, -maxY, maxY), mapCameraPosition.z);

        player.simulated = false;
        enemy.simulated = false;
        float elapsed = 0f;
        const float duration = 0.45f;
        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / duration));
            SetVisualPosition(player, Vector2.Lerp(a, targetA, t));
            SetVisualPosition(enemy, Vector2.Lerp(b, targetB, t));
            sceneCamera.transform.position = Vector3.Lerp(cameraStart, cameraTarget, t);
            sceneCamera.orthographicSize = Mathf.Lerp(sizeStart, sizeTarget, t);
            yield return null;
        }
        SetVisualPosition(player, targetA);
        SetVisualPosition(enemy, targetB);
        player.simulated = true;
        enemy.simulated = true;
        Physics2D.SyncTransforms();
        positioning = null;
        mode = Mode.Battle;
        turns.BeginEncounter();
    }

    private static void SetVisualPosition(Rigidbody2D body, Vector2 position)
    {
        Vector3 current = body.transform.position;
        body.transform.position = new Vector3(position.x, position.y, current.z);
    }

    public void EnterExploration()
    {
        if (positioning != null) StopCoroutine(positioning);
        positioning = null;
        player.simulated = true;
        enemy.simulated = true;
        player.linearVelocity = Vector2.zero;
        input = Vector2.zero;
        mode = Mode.Exploration;
        armed = Vector2.Distance(player.position, enemy.position) > encounterDistance + 0.35f;
        sceneCamera.transform.position = mapCameraPosition;
        sceneCamera.orthographicSize = mapCameraSize;
        turns.ShowExploration();
        if (returnButton != null) returnButton.interactable = false;
    }

    private void LateUpdate()
    {
        if (returnButton != null && mode != Mode.Exploration && !returnButton.interactable)
            returnButton.interactable = true;
    }
}
