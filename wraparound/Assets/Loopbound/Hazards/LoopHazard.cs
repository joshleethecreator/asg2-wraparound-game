using UnityEngine;

// The root pivot is on the walking surface. The trigger is never a solid platform.
[DisallowMultipleComponent]
[RequireComponent(typeof(BoxCollider2D), typeof(SpriteRenderer))]
public sealed class LoopHazard : MonoBehaviour
{
    public enum Kind { ElectrifiedFloor, SecurityScanner, ElectricArc }
    public enum Power { Always, AfterKey, AfterCoreA }
    public enum Phase { Off, Safe, Warning, Active }

    [SerializeField] private Kind kind;
    [SerializeField] private Sprite[] frames;
    [Tooltip("After Key means Core B in Sync Hub. After Core A requires the Sync Hub lift.")]
    public Power activation = Power.Always;
    [Min(1f)] public float framesPerSecond = 12f;
    [Header("Scanner cycle in seconds")]
    [Min(.1f)] public float safeDuration = 2.5f;
    [Min(.1f)] public float warningDuration = .8f;
    [Min(.1f)] public float dangerDuration = 1.5f;
    [Tooltip("Seconds into the cycle when power starts. Use 2.4 for a half-cycle offset at default timings.")]
    public float phaseOffset;
    public Phase State { get; private set; }

    private SpriteRenderer face;
    private BoxCollider2D zone;
    private LevelFlow flow;
    private Level03PowerLift lift;
    private TransitDepot depot;
    private CalibrationRoom calib;
    private LoopAudio audioBus;
    private float clock;

    private void Awake()
    {
        face = GetComponent<SpriteRenderer>();
        zone = GetComponent<BoxCollider2D>();
        zone.isTrigger = true;
    }

    private void OnEnable()
    {
        flow = FindObjectOfType<LevelFlow>();
        lift = FindObjectOfType<Level03PowerLift>();
        depot = FindObjectOfType<TransitDepot>();
        calib = FindObjectOfType<CalibrationRoom>();
        audioBus = FindObjectOfType<LoopAudio>();
        if (flow) flow.CompletionChanged += OnCompletion;
        if (frames == null || frames.Length == 0 || (kind == Kind.SecurityScanner && frames.Length != 3))
        {
            Debug.LogError("Missing hazard sprites. Restore the original prefab.", this);
            enabled = false;
            return;
        }
        OnCompletion(flow && flow.IsComplete);
    }

    private void OnDisable()
    {
        if (flow) flow.CompletionChanged -= OnCompletion;
        zone.enabled = false;
        face.enabled = false;
        State = Phase.Off;
    }

    private void OnCompletion(bool complete)
    {
        clock = 0;
        Refresh(complete);
    }

    private void FixedUpdate()
    {
        clock += Time.fixedDeltaTime;
        Refresh(flow && flow.IsComplete);
    }

    private void Refresh(bool complete)
    {
        bool powered = activation == Power.Always ||
            (activation == Power.AfterKey && flow && flow.HasKey) ||
            (activation == Power.AfterCoreA && lift && lift.Powered);
        if (!powered || complete)
        {
            clock = 0;
            zone.enabled = false;
            face.enabled = false;
            State = Phase.Off;
            return;
        }
        face.enabled = true;
        if (kind == Kind.SecurityScanner)
        {
            float time = Mathf.Repeat(clock + phaseOffset, safeDuration + warningDuration + dangerDuration);
            Phase next = time < safeDuration ? Phase.Safe :
                time < safeDuration + warningDuration ? Phase.Warning : Phase.Active;
            if (next != State && !audioBus) audioBus = FindObjectOfType<LoopAudio>();
            if (next != State && audioBus)
            {
                if (next == Phase.Warning) audioBus.Fx("error", .19f, 1.1f);
                if (next == Phase.Active) audioBus.Fx("laserSmall", .16f, .85f);
            }
            State = next;
            face.sprite = frames[(int)next - 1];
            face.color = new Color(1,1,1,next == Phase.Warning ? .76f + .24f * Mathf.Sin(time * 27) : 1);
        }
        else
        {
            State = Phase.Active;
            face.sprite = frames[Mathf.FloorToInt(clock * framesPerSecond) % frames.Length];
        }
        zone.enabled = State == Phase.Active;
    }

    private void OnTriggerEnter2D(Collider2D other) => Hit(other);
    private void OnTriggerStay2D(Collider2D other) => Hit(other);

    private void Hit(Collider2D other)
    {
        if (!isActiveAndEnabled || State != Phase.Active || !other.attachedRigidbody) return;
        var player = other.attachedRigidbody.GetComponent<PlayerController2D>();
        if (!player || (flow && (!flow.IsPlayer(other) || flow.IsComplete))) return;
        if (lift && lift.Powered) lift.RecoverFromHazard();
        else if (depot && depot.HasCheckpoint) depot.RecoverFromHazard();
        else if (calib && calib.HasCheckpoint) calib.RecoverFromHazard();
        else if (flow) flow.RestartLevel();
        else player.ResetToSpawn();
    }
}
