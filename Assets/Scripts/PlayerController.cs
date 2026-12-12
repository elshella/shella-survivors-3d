using UnityEngine;

// Moves the player on the XZ plane (the player root rides at y = 1, the
// centre of the placeholder capsule). Input comes from a VirtualJoystick
// when one is wired; otherwise WASD / arrow keys, so the same build can be
// driven from a keyboard in the editor or a desktop test build.
public class PlayerController : MonoBehaviour
{
    public float moveSpeed = 5.5f;
    public float arenaRadius = 45f;
    public float turnSpeed = 12f;
    public VirtualJoystick joystick;

    void Awake()
    {
        EnsurePlaceholderVisual();
    }

    void Update()
    {
        Vector2 input = ReadInput();
        if (input.sqrMagnitude > 1f) input = input.normalized;

        Vector3 move = new Vector3(input.x, 0f, input.y);
        if (move.sqrMagnitude > 0.0001f)
        {
            transform.position += move * moveSpeed * Time.deltaTime;
            Quaternion face = Quaternion.LookRotation(move);
            transform.rotation = Quaternion.Slerp(transform.rotation, face, turnSpeed * Time.deltaTime);
        }
        ClampToArena();
    }

    public Vector2 ReadInput()
    {
        if (joystick != null) return joystick.Value;

        float x = 0f, y = 0f;
        if (Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow)) x -= 1f;
        if (Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow)) x += 1f;
        if (Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow)) y -= 1f;
        if (Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow)) y += 1f;
        return new Vector2(x, y);
    }

    void ClampToArena()
    {
        Vector3 p = transform.position;
        Vector2 flat = new Vector2(p.x, p.z);
        if (flat.magnitude > arenaRadius)
        {
            flat = flat.normalized * arenaRadius;
            p.x = flat.x;
            p.z = flat.y;
        }
        p.y = 1f;
        transform.position = p;
    }

    // If the scene builder (or a future scene) gave us no mesh, build a
    // simple teal capsule so the player is always visible.
    void EnsurePlaceholderVisual()
    {
        if (GetComponent<MeshRenderer>() != null || GetComponentInChildren<MeshRenderer>() != null) return;
        var body = GameObject.CreatePrimitive(PrimitiveType.Capsule);
        body.name = "PlayerBody";
        body.transform.SetParent(transform, false);
        body.transform.localPosition = Vector3.zero;
        var mat = new Material(Shader.Find("Standard"));
        mat.color = new Color(0.15f, 0.85f, 0.8f);
        body.GetComponent<MeshRenderer>().material = mat;
    }
}
