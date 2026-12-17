using UnityEngine;

/// <summary>First-person controller: walk, sprint, crouch (Drop/Cover), camera shake and health.</summary>
public class PlayerController : MonoBehaviour
{
    public CharacterController cc;
    public Transform head;
    public Camera cam;

    public float maxHealth = 100f;
    public float health = 100f;
    public string lastReason = "";

    public bool canControl;
    public bool crouching;
    public bool inCoverZone;   // set by GameManager (standing under table/desk footprint)
    public bool covering;      // crouching AND inside a cover zone
    public float shake;        // 0..1, earthquake intensity (set by GameManager)
    public float hurtFlash;    // 0..1, red screen flash

    public float walkSpeed = 3.6f;
    public float runSpeed = 6.0f;
    public float crouchSpeed = 1.6f;
    public float sensitivity = 2.0f;

    float pitch, yaw, vy;
    float camHeight = 1.6f;

    public void Spawn(Vector3 pos, float yawDeg)
    {
        cc.enabled = false;
        transform.position = pos;
        cc.height = 1.8f;
        cc.center = new Vector3(0f, 0.9f, 0f);
        cc.enabled = true;
        yaw = yawDeg;
        pitch = 0f;
        vy = 0f;
        crouching = false;
        covering = false;
        inCoverZone = false;
        shake = 0f;
        hurtFlash = 0f;
        health = maxHealth;
        lastReason = "";
        camHeight = 1.6f;
        transform.rotation = Quaternion.Euler(0f, yaw, 0f);
        head.localPosition = new Vector3(0f, camHeight, 0f);
        head.localRotation = Quaternion.identity;
        canControl = true;
    }

    public void Damage(float amount, string reason, bool crouchHelps)
    {
        if (health <= 0f) return;
        if (crouchHelps)
        {
            if (covering) amount = 0f;          // under a sturdy table = protected
            else if (crouching) amount *= 0.5f; // covering head/neck in the open = half damage
        }
        if (amount <= 0f) return;
        health = Mathf.Max(0f, health - amount);
        lastReason = reason;
        hurtFlash = 1f;
    }

    public void Heal(float amount)
    {
        health = Mathf.Min(maxHealth, health + amount);
    }

    void Update()
    {
        if (!canControl) return;

        // ----- look -----
        Vector2 l = GInput.Look() * sensitivity;
        yaw += l.x;
        pitch = Mathf.Clamp(pitch - l.y, -80f, 80f);
        transform.rotation = Quaternion.Euler(0f, yaw, 0f);

        // ----- crouch (hold) -----
        bool wantCrouch = GInput.Crouch();
        if (wantCrouch) crouching = true;
        else if (crouching)
        {
            // can't stand up if something (table top) is right above us
            if (!Physics.Raycast(transform.position + Vector3.up * 0.4f, Vector3.up, 1.2f, ~0, QueryTriggerInteraction.Ignore))
                crouching = false;
        }

        // ----- move -----
        Vector2 m = GInput.Move();
        float speed = crouching ? crouchSpeed : (GInput.Sprint() ? runSpeed : walkSpeed);
        if (shake > 0.05f) speed *= Mathf.Lerp(1f, 0.55f, shake);
        Vector3 dir = transform.right * m.x + transform.forward * m.y;
        dir = Vector3.ClampMagnitude(dir, 1f) * speed;

        // stagger while the ground shakes
        if (shake > 0.05f)
        {
            float k = crouching ? 0.3f : 1f;
            float nx = Mathf.PerlinNoise(Time.time * 3f, 0.3f) - 0.5f;
            float nz = Mathf.PerlinNoise(0.7f, Time.time * 3f) - 0.5f;
            dir += new Vector3(nx, 0f, nz) * shake * 4f * k;
        }

        if (cc.isGrounded && vy < 0f) vy = -2f;
        vy -= 18f * Time.deltaTime;
        dir.y = vy;
        cc.Move(dir * Time.deltaTime);

        // ----- capsule + camera height -----
        float targetH = crouching ? 0.9f : 1.8f;
        cc.height = Mathf.MoveTowards(cc.height, targetH, 6f * Time.deltaTime);
        cc.center = new Vector3(0f, cc.height * 0.5f, 0f);
        camHeight = Mathf.Lerp(camHeight, crouching ? 0.75f : 1.6f, 10f * Time.deltaTime);

        // ----- camera shake -----
        Vector3 off = Vector3.zero;
        float roll = 0f;
        if (shake > 0.01f)
        {
            float t = Time.time * 25f;
            off = new Vector3(Mathf.PerlinNoise(t, 1f) - 0.5f, Mathf.PerlinNoise(2f, t) - 0.5f, 0f) * 0.12f * shake;
            roll = (Mathf.PerlinNoise(t, 5f) - 0.5f) * 8f * shake;
        }
        head.localPosition = new Vector3(0f, camHeight, 0f) + off;
        head.localRotation = Quaternion.Euler(pitch, 0f, roll);
    }
}
