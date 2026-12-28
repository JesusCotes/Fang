using UnityEngine;

// Puerta activada por una señal de puzle.
// Al abrirse desactiva su collider (para que Link pueda pasar) y desliza el visual.
// No necesita saber quién la activa: escucha un signalId del PuzzleSignalBus.
public class Door : MonoBehaviour
{
    [Header("Señal")]
    [Tooltip("La apertura se controla con una llave mediante KeyDoorInteractable.")]
    [SerializeField] private bool keyControlled;
    [Tooltip("Canal del puzle que escucha esta puerta.")]
    [PuzzleSignalId]
    [SerializeField] private string signalId = "puerta";
    [Tooltip("Si se abre una vez, ya no se vuelve a cerrar. Necesario para puzles donde el peso se retira después.")]
    [SerializeField] private bool openOnce = true;

    [Header("Piezas")]
    [SerializeField] private Collider2D blockingCollider;
    [Tooltip("Transform que se desliza al abrir. Si se deja vacío se usa el de esta puerta.")]
    [SerializeField] private Transform visual;
    [SerializeField] private Vector2 openOffset = new Vector2(0f, -2f);

    [Header("Animación")]
    [SerializeField] private float openDuration = 0.35f;

    private Vector3 closedPosition;
    private float progress;
    private bool isOpen;
    private bool pendingClose;

    public bool IsOpen => isOpen;
    public bool CanUnlockWithKey => keyControlled && !isOpen;

    private void Awake()
    {
        if (blockingCollider == null) blockingCollider = GetComponent<Collider2D>();
        if (visual == null) visual = transform;

        closedPosition = visual.localPosition;
    }

    private void OnEnable()
    {
        SaveService.TraceSceneStep("Door.OnEnable begin " + name);
        if (keyControlled) return;
        if (openOnce && WorldSaveState.DoorLatched(this)) ApplySignal(true, true);
        PuzzleSignalBus.Subscribe(signalId, OnSignalChanged);

        // Si la placa ya estaba pulsada antes de que esta puerta existiera, arranca abierta.
        ApplySignal(PuzzleSignalBus.GetSignal(signalId), true);
        SaveService.TraceSceneStep("Door.OnEnable end " + name);
    }

    private void OnDisable()
    {
        if (keyControlled) return;
        PuzzleSignalBus.Unsubscribe(signalId, OnSignalChanged);
    }

    public void UnlockWithKey()
    {
        if (keyControlled && !isOpen) ApplySignal(true, false);
    }

    public void RestoreWorldState()
    {
        if (!keyControlled && openOnce && WorldSaveState.DoorLatched(this))
            ApplySignal(true, true);
    }

    private void OnSignalChanged(bool value)
    {
        ApplySignal(value, false);
    }

    private void ApplySignal(bool open, bool instant)
    {
        if (openOnce && isOpen) return;
        pendingClose = false;
        // Mantiene libre el paso hasta que salgan los personajes o la caja.
        if (!open && !instant && isOpen && PassageOccupied())
        {
            pendingClose = true;
            return;
        }

        isOpen = open;
        if (open && openOnce && !keyControlled) WorldSaveState.LatchDoor(this);

        if (blockingCollider != null) blockingCollider.enabled = !open;

        if (instant)
        {
            progress = open ? 1f : 0f;
            visual.localPosition = closedPosition + (Vector3)(openOffset * progress);
        }
    }

    private void Update()
    {
        if (pendingClose && !PassageOccupied()) ApplySignal(false, false);
        float target = isOpen ? 1f : 0f;
        if (Mathf.Approximately(progress, target)) return;

        progress = Mathf.MoveTowards(progress, target, Time.deltaTime / Mathf.Max(0.01f, openDuration));
        visual.localPosition = closedPosition + (Vector3)(openOffset * progress);
    }

    private bool PassageOccupied()
    {
        if (!(blockingCollider is BoxCollider2D box)) return false;
        Vector3 scale = box.transform.lossyScale;
        Vector2 size = Vector2.Scale(box.size, new Vector2(Mathf.Abs(scale.x), Mathf.Abs(scale.y)));
        Vector2 center = box.transform.TransformPoint(box.offset);
        foreach (var hit in Physics2D.OverlapBoxAll(center, size, box.transform.eulerAngles.z))
        {
            if (hit.isTrigger || hit.transform.IsChildOf(transform)) continue;
            if (hit.GetComponentInParent<BaseCharacter>() != null ||
                hit.GetComponentInParent<PushableObject>() != null) return true;
        }
        return false;
    }
}
