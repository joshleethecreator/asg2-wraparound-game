using UnityEngine;

// Vertical camera follow (30%-60% dead zone), wrap beacons, and key checkpoint for Level 01 Calibration Room.
[DefaultExecutionOrder(200)]
public sealed class CalibrationRoom : MonoBehaviour
{
    public const float CamMinY = 0.00f;
    public const float CamMaxY = 6.75f;

    private static readonly Vector2 KeyCheckpointPos = new Vector2(2.60f, -2.42f);
    private static readonly Color BrassColor = new Color(1f, 0.78f, 0.41f, 1f);
    private static readonly Color ActiveTealColor = new Color(0.35f, 0.94f, 0.83f, 1f);

    private LevelFlow flow;
    private PlayerController2D controller;
    private Rigidbody2D pip;
    private Sprite square;
    private Transform machinery;
    private Transform skyline;
    private SpriteRenderer sky;

    private LoopHazard h2Scanner;
    private SpriteRenderer[] keyFlagRenderers;

    private float target = CamMinY;
    private float speed;
    private float recoverCooldown;
    private bool snapNext;

    public bool AtKeyCheckpoint { get; private set; }
    public bool HasCheckpoint => flow != null && flow.HasKey && AtKeyCheckpoint;
    public int Resets { get; private set; }

    private void Awake()
    {
        flow = FindObjectOfType<LevelFlow>();
        controller = FindObjectOfType<PlayerController2D>();
        if (controller != null)
            pip = controller.GetComponent<Rigidbody2D>();

        foreach (var sr in FindObjectsOfType<SpriteRenderer>(true))
        {
            if (sr.sprite != null && sr.name.StartsWith("Calib "))
            {
                square = sr.sprite;
                break;
            }
        }

        foreach (var h in FindObjectsOfType<LoopHazard>(true))
        {
            if (h.name.StartsWith("H2"))
            {
                h2Scanner = h;
                break;
            }
        }
    }

    private void OnEnable()
    {
        if (flow != null)
        {
            flow.KeyStateChanged += OnKeyChanged;
            flow.CompletionChanged += OnCompletionChanged;
        }
    }

    private void OnDisable()
    {
        if (flow != null)
        {
            flow.KeyStateChanged -= OnKeyChanged;
            flow.CompletionChanged -= OnCompletionChanged;
        }
    }

    public bool ScannerSafe(int id)
    {
        if (id == 2)
            return h2Scanner != null && h2Scanner.State == LoopHazard.Phase.Safe;
        return true;
    }

    public void SetScenery(SpriteRenderer back, SpriteRenderer dawn)
    {
        machinery = back.transform;
        skyline = dawn.transform;
        sky = dawn;

        // Three leftward wrap beacons (W1..W3) and checkpoint flag on Calib 03.
        CreateWrapChevron(-9.50f, -3.45f, -1);
        CreateWrapChevron(-9.50f, 0.55f, -1);
        CreateWrapChevron(-9.50f, 4.05f, -1);
        keyFlagRenderers = CreateCheckpointFlag(2.60f, -2.90f);

        target = CamMinY;
        Follow(true);
    }

    private void OnKeyChanged(bool hasKey)
    {
        AtKeyCheckpoint = hasKey;
    }

    private void OnCompletionChanged(bool complete)
    {
        if (complete)
            return;

        AtKeyCheckpoint = false;
        Resets = 0;
        recoverCooldown = 0f;
        speed = 0f;
        target = CamMinY;
        transform.position = new Vector3(0f, CamMinY, transform.position.z);
        Follow(true);
    }

    private void FixedUpdate()
    {
        if (pip == null || (flow != null && flow.IsComplete))
            return;

        if (recoverCooldown > 0f)
            recoverCooldown = Mathf.Max(0f, recoverCooldown - Time.fixedDeltaTime);

        if (pip.position.y < -6.50f)
            RecoverFromHazard();
    }

    public void RecoverFromHazard()
    {
        if (recoverCooldown > 0f || (flow != null && flow.IsComplete))
            return;

        recoverCooldown = 0.20f;

        if (!HasCheckpoint)
        {
            if (flow != null)
                flow.RestartLevel();
            return;
        }

        Resets++;
        if (pip != null)
        {
            pip.position = KeyCheckpointPos;
            pip.velocity = Vector2.zero;
        }
        if (controller != null)
            controller.ClearJumpState();

        snapNext = true;
    }

    public string RouteHint()
    {
        if (pip == null)
            return "Jump the electrified grate and wrap left to find the key.";

        Vector2 p = pip.position;
        bool hasKey = flow != null && flow.HasKey;

        if (!hasKey)
        {
            if (p.y < -3.30f && p.x < 0f)
            {
                return p.x > -7.75f
                    ? "Jump left over the electrified grate."
                    : "Walk through the left edge to appear on the right.";
            }
            if (p.y < -3.30f && p.x >= 0f)
                return "Jump up-left to grab the golden key.";
            return "Collect the key on the deck to power the upper scanner.";
        }

        if (p.y < -0.50f)
            return "Climb left up the staggered steps toward the second wrap.";
        if (p.y < 1.20f)
        {
            return p.x < 0f
                ? "Jump through the left edge to reach the right step."
                : "Climb up-left toward the wide takeoff deck.";
        }
        if (p.y < 3.60f)
        {
            return p.x > 0f
                ? "Jump up-left onto the wide takeoff deck."
                : "Jump through the left edge to the observation deck.";
        }
        if (p.y < 4.90f)
            return "Observe the scanner ahead, then jump onto its deck.";
        if (p.y < 6.20f)
        {
            if (p.x <= 0.10f)
                return "Jump across the final gap to the exit platform.";
            return ScannerSafe(2)
                ? "Cross left through the scanner now!"
                : "Wait for the scanner to turn teal, then cross left.";
        }

        return "Enter the unlocked exit door.";
    }

    private void LateUpdate()
    {
        if (Time.timeScale == 0f)
            return;

        Follow(snapNext);
        snapNext = false;

        SetFlagColor(keyFlagRenderers, AtKeyCheckpoint ? ActiveTealColor : BrassColor);
    }

    private void Follow(bool snap)
    {
        if (pip == null)
            return;

        Vector3 pos = transform.position;
        float y = pip.position.y;

        // 30%-60% vertical stability dead zone on 11.25U view height: [pos.y - 2.25, pos.y + 1.125].
        if (snap)
            target = y + 1.10f;
        else if (y > pos.y + 1.125f)
            target = Mathf.Max(target, y + 0.55f);
        else if (y < pos.y - 2.25f)
            target = Mathf.Min(target, y + 1.85f);

        target = Mathf.Clamp(target, CamMinY, CamMaxY);
        if (snap)
            speed = 0f;

        pos.x = 0f;
        pos.y = snap ? target : Mathf.SmoothDamp(pos.y, target, ref speed, 0.19f);
        transform.position = pos;

        if (machinery == null || skyline == null || sky == null)
            return;

        float progress = Mathf.InverseLerp(CamMinY, CamMaxY, pos.y);
        machinery.position = new Vector3(0f, pos.y + 1.00f - 2.00f * progress, 0f);
        skyline.position = new Vector3(0f, pos.y + 0.80f - 1.60f * progress, 0f);
        sky.color = new Color(0.79f, 0.80f, 0.82f, 0.65f * Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.8f, CamMaxY, pos.y)));
    }

    private void CreateWrapChevron(float x, float y, int direction)
    {
        if (square == null)
            return;

        var marker = new GameObject("Wrap beacon").transform;
        marker.position = new Vector3(x, y, 0f);
        for (int j = 0; j < 2; j++)
        {
            for (int i = -1; i <= 1; i += 2)
            {
                var r = new GameObject("Brass signal").AddComponent<SpriteRenderer>();
                r.sprite = square;
                r.sortingOrder = 6;
                r.color = BrassColor;
                r.transform.SetParent(marker, false);
                r.transform.localPosition = new Vector3(direction * j * 0.13f, i * 0.055f, 0f);
                r.transform.localScale = new Vector3(0.155f, 0.045f, 1f);
                r.transform.localRotation = Quaternion.Euler(0f, 0f, -i * direction * 45f);
            }
        }
    }

    private SpriteRenderer[] CreateCheckpointFlag(float x, float y)
    {
        if (square == null)
            return null;

        var root = new GameObject("Checkpoint beacon").transform;
        root.position = new Vector3(x, y, 0f);

        var pole = new GameObject("Pole").AddComponent<SpriteRenderer>();
        pole.sprite = square;
        pole.sortingOrder = 6;
        pole.color = BrassColor;
        pole.transform.SetParent(root, false);
        pole.transform.localPosition = new Vector3(0f, 0.28f, 0f);
        pole.transform.localScale = new Vector3(0.05f, 0.56f, 1f);

        var flag = new GameObject("Flag").AddComponent<SpriteRenderer>();
        flag.sprite = square;
        flag.sortingOrder = 7;
        flag.color = BrassColor;
        flag.transform.SetParent(root, false);
        flag.transform.localPosition = new Vector3(0.14f, 0.44f, 0f);
        flag.transform.localScale = new Vector3(0.24f, 0.16f, 1f);

        return new[] { pole, flag };
    }

    private static void SetFlagColor(SpriteRenderer[] renderers, Color color)
    {
        if (renderers == null)
            return;

        for (int i = 0; i < renderers.Length; i++)
        {
            if (renderers[i] != null)
                renderers[i].color = color;
        }
    }
}
