using UnityEngine;

// Keeps the top-down camera glued above/behind the player at a fixed offset.
// The tilt (rotation) is set once by the scene builder; this only moves the
// position, with a little exponential smoothing so it does not jitter.
public class CameraFollow : MonoBehaviour
{
    public Transform target;
    public Vector3 offset = new Vector3(0f, 18f, -10f);
    public float smooth = 6f;

    void LateUpdate()
    {
        if (target == null) return;
        Vector3 goal = target.position + offset;
        float blend = 1f - Mathf.Exp(-smooth * Time.deltaTime);
        transform.position = Vector3.Lerp(transform.position, goal, blend);
    }
}
