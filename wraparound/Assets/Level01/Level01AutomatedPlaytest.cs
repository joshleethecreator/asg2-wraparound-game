using System;
using System.Collections;
using System.IO;
using System.Reflection;
using UnityEngine;

// Opt-in integration runner. Drives the existing controller's input queue, not a
// substitute physics model. Inert in ordinary play; enabled only by command line.
[DefaultExecutionOrder(10000)]
public sealed class Level01AutomatedPlaytest : MonoBehaviour
{
    private PlayerController2D player;
    private Rigidbody2D body;
    private LevelFlow level;
    private FieldInfo moveInput;
    private float direction;
    private bool jump;
    private bool active, recording;
    private string evidence;
    private int frame;
    private float lastX;
    private int wraps;

    private IEnumerator Start()
    {
        if (Array.IndexOf(Environment.GetCommandLineArgs(), "-level01-autotest") < 0) yield break;
        active = true;
        player = FindObjectOfType<PlayerController2D>();
        body = player.GetComponent<Rigidbody2D>();
        level = FindObjectOfType<LevelFlow>();
        moveInput = typeof(PlayerController2D).GetField("moveInput", BindingFlags.Instance | BindingFlags.NonPublic);
        evidence = Environment.GetEnvironmentVariable("LEVEL01_EVIDENCE_DIR");
        if (string.IsNullOrEmpty(evidence)) evidence = Path.Combine(Application.persistentDataPath, "Level01Evidence");
        Directory.CreateDirectory(evidence);
        Debug.Log("LEVEL01_TEST_BEGIN Unity=" + Application.unityVersion);
        yield return new WaitForSeconds(1f);
        Snapshot("00-initial-preview");
        Check(Application.unityVersion == "2022.3.62f1", "exact_editor_version");

        // Locked door must not complete the scene.
        body.position = new Vector2(-7.4f, 7.45f); body.velocity = Vector2.zero;
        yield return new WaitForSeconds(.3f);
        Check(!level.HasKey && !level.IsComplete, "locked_exit_blocks_completion");
        Reset(); yield return new WaitForSeconds(.5f);

        foreach (float vertical in new[] {0f, 4f, -4f})
        {
            body.position = new Vector2(-9.97f, -1f);
            body.velocity = new Vector2(-6f, vertical);
            direction = -1f;
            yield return new WaitForFixedUpdate();
            yield return new WaitForFixedUpdate();
            Check(body.position.x > 8f && Mathf.Abs(body.position.y + 1f) < .5f,
                "left_wrap_height_" + vertical);
            Check(body.velocity.x < 0f, "left_wrap_direction_" + vertical);
            body.position = new Vector2(9.97f, -1f);
            body.velocity = new Vector2(6f, vertical);
            direction = 1f;
            yield return new WaitForFixedUpdate();
            yield return new WaitForFixedUpdate();
            Check(body.position.x < -8f && Mathf.Abs(body.position.y + 1f) < .5f,
                "right_wrap_height_" + vertical);
            Check(body.velocity.x > 0f, "right_wrap_direction_" + vertical);
        }

        Reset(); yield return new WaitForSeconds(.5f);
        body.position = new Vector2(1.55f, -2.27f); body.velocity = Vector2.zero;
        yield return new WaitForSeconds(.3f);
        Check(level.HasKey, "key_pickup");
        level.RestartLevel();
        yield return new WaitForSeconds(.3f);
        Check(!level.HasKey && !level.IsComplete, "retry_resets_level_state");
        Check(FindObjectOfType<LevelKey>().GetComponent<SpriteRenderer>().enabled, "retry_restores_key");

        // A ground crossing with a key must remain below the raised exit platform.
        level.CollectKey();
        body.position = new Vector2(9.7f, -3.725f); body.velocity = Vector2.zero; direction = 1f;
        yield return new WaitForSeconds(.7f); direction = 0f;
        Check(!level.IsComplete && body.position.y < -2f, "ground_return_cannot_skip_high_route");

        Reset(); yield return new WaitForSeconds(.5f);
        Vector2 before = body.position;
        Time.timeScale = 0f;
        yield return new WaitForSecondsRealtime(.4f);
        Check(Vector2.Distance(before, body.position) < .01f, "paused_physics_stops");
        Time.timeScale = 1f;

        for (int attempt = 1; attempt <= 3; attempt++)
        {
            Reset(); yield return new WaitForSeconds(.5f);
            if (attempt == 3)
            {
                recording = true;
                StartCoroutine(RecordFrames());
                Snapshot("01-start");
                yield return new WaitForSeconds(2f);
            }
            int startWraps = wraps;
            yield return MoveTo(-5.8f);
            jump = true; direction = -1f;
            yield return Until(() => body.position.x > 8.5f, 5f, "ground_crossing");
            yield return MoveTo(5.1f);
            yield return JumpTo(2.1f, -2.425f);
            yield return MoveTo(1.55f);
            direction = 0f; yield return new WaitForSeconds(.25f);
            Check(level.HasKey, "route_key_" + attempt);
            if (attempt == 3) Snapshot("02-key-acquired");
            yield return MoveTo(0.85f);
            yield return JumpTo(-2.0f, -1.125f);
            yield return MoveTo(-3.2f);
            yield return JumpTo(-6.2f, 0.175f);
            yield return MoveTo(-8.8f);
            jump = true; direction = -1f;
            yield return Until(() => body.position.x > 8.5f, 2.5f, "mid_air_wrap");
            yield return Until(() => StandingAt(0.975f), 2.5f, "mid_landing");
            yield return MoveTo(4.9f);
            yield return JumpTo(0.5f, 2.325f);
            yield return MoveTo(-1.2f);
            yield return JumpTo(-4.8f, 3.675f);
            yield return MoveTo(-8.8f);
            if (attempt == 3) Snapshot("03-high-launch");
            jump = true; direction = -1f;
            yield return Until(() => body.position.x > 8.5f, 2.5f, "upper_wrap");
            yield return Until(() => StandingAt(4.475f), 2.5f, "upper_landing");
            yield return MoveTo(4.9f);
            yield return JumpTo(2.2f, 5.825f);
            var h2 = Array.Find(FindObjectsOfType<LoopHazard>(), h => h.name.StartsWith("H2"));
            yield return Until(() => h2 == null || h2.State == LoopHazard.Phase.Safe, 6f, "wait_h2_safe");
            yield return MoveTo(-1.9f);
            yield return JumpTo(-5.0f, 7.175f);
            Check(StandingAt(7.175f), "grounded_return_landing_" + attempt);
            if (attempt == 3)
            {
                Snapshot("04-return-landed");
                yield return new WaitForSeconds(.5f);
            }
            direction = -1f;
            yield return Until(() => level.IsComplete, 3f, "raised_exit");
            direction = 0f;
            Check(wraps - startWraps >= 3, "required_three_crossings_" + attempt);
            Debug.Log("LEVEL01_ROUTE_PASS " + attempt);
            if (attempt == 3)
            {
                Snapshot("05-completed");
                yield return new WaitForSeconds(3f);
                recording = false;
            }
        }
        File.WriteAllText(Path.Combine(evidence, "result.txt"),
            "PASS\nUnity " + Application.unityVersion + "\n3 full physics/controller route repetitions.\n" +
            "Tests inject the shared controller input queue; physical keyboard interaction was not automated.\n");
        Debug.Log("LEVEL01_TEST_PASS");
        yield return new WaitForSeconds(.5f);
        Application.Quit(0);
    }

    private IEnumerator RecordFrames()
    {
        string folder = Path.Combine(evidence, "frames"); Directory.CreateDirectory(folder);
        while (recording)
        {
            yield return new WaitForEndOfFrame();
            ScreenCapture.CaptureScreenshot(Path.Combine(folder, "frame" + (frame++).ToString("D5") + ".png"));
            yield return new WaitForSecondsRealtime(.1f);
        }
    }

    private void Snapshot(string name)
    {
        StartCoroutine(SaveStill(name));
    }

    private IEnumerator SaveStill(string name)
    {
        yield return new WaitForEndOfFrame();
        var texture=ScreenCapture.CaptureScreenshotAsTexture();
        File.WriteAllBytes(Path.Combine(evidence,name+".png"),texture.EncodeToPNG());
        Destroy(texture);
    }

    private bool StandingAt(float y)
    {
        if(Mathf.Abs(body.position.y-y)>.09f || Mathf.Abs(body.velocity.y)>.1f) return false;
        var contacts=new ContactPoint2D[8];int count=body.GetContacts(contacts);
        for(int i=0;i<count;i++) if(contacts[i].normal.y>.55f) return true;
        return false;
    }

    private void Reset()
    {
        direction = 0f; jump = false; body.simulated = true; player.enabled = true;
        level.RestartLevel(); lastX = body.position.x;
    }

    private IEnumerator MoveTo(float x)
    {
        yield return Until(() => {
            direction = Mathf.Abs(body.position.x - x) < .09f ? 0f : Mathf.Sign(x - body.position.x);
            return direction == 0f;
        }, 4f, "move_to_" + x);
    }

    private IEnumerator JumpTo(float x, float y)
    {
        Debug.Log("LEVEL01_JUMP_BEGIN target=" + x + " pos=" + body.position + " velocity=" + body.velocity);
        Snapshot("debug-step-" + x);
        jump = true;
        yield return new WaitForSeconds(.12f);
        Debug.Log("LEVEL01_JUMP_LAUNCHED target=" + x + " pos=" + body.position + " velocity=" + body.velocity);
        float nextTrace = Time.time + .12f;
        yield return Until(() => {
            direction = Mathf.Abs(body.position.x - x) < .1f ? 0f : Mathf.Sign(x - body.position.x);
            if (Time.time >= nextTrace)
            {
                Debug.Log("LEVEL01_JUMP_TRACE target=" + x + " pos=" + body.position + " velocity=" + body.velocity);
                nextTrace = Time.time + .12f;
            }
            return Mathf.Abs(body.position.x-x)<.13f && StandingAt(y);
        }, 4f, "land_on_step_" + x);
        Debug.Log("LEVEL01_STEP_PASS target=" + x + " pos=" + body.position);
        direction = 0f; yield return new WaitForSeconds(.12f);
    }

    private IEnumerator Until(Func<bool> condition, float seconds, string label)
    {
        float end = Time.realtimeSinceStartup + seconds;
        while (!condition())
        {
            if (Time.realtimeSinceStartup > end) { Check(false, label + "_timeout pos=" + body.position); yield break; }
            yield return null;
        }
    }

    private void Check(bool passed, string label)
    {
        Debug.Log("LEVEL01_CHECK " + (passed ? "PASS " : "FAIL ") + label);
        if (passed) return;
        File.WriteAllText(Path.Combine(evidence, "result.txt"), "FAIL " + label);
        recording = false; active = false;
        Application.Quit(2);
        throw new Exception("Level01 integration test failed: " + label);
    }

    private void LateUpdate()
    {
        if (!active || player == null || moveInput == null) return;
        if (Mathf.Abs(body.position.x - lastX) > 15f) wraps++;
        lastX = body.position.x;
        moveInput.SetValue(player, direction);
        if (jump) { player.QueueJump(); jump = false; }
    }
}
