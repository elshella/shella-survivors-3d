using System.Collections.Generic;
using UnityEngine;

// THE signature weapon. A ring of glowing swords orbits the player; whenever
// an enemy comes into range, a free sword launches at it, strikes, and flies
// back to its orbit slot. Per-sword state machine:
//   Orbit -> Strike -> Return -> Cooldown -> Orbit
// Swords are plain primitives built in code (flat blade + gold guard + grip)
// with a bright cyan emissive material — no model files needed.
public class OrbitingSwords : MonoBehaviour
{
    public int swordCount = 3;
    public float orbitRadius = 2.3f;
    public float orbitSpeedDeg = 160f;
    public float damage = 25f;
    public float strikeRange = 7f;
    public float strikeSpeed = 20f;
    public float returnSpeed = 24f;
    public float relaunchDelay = 0.12f;

    enum State { Orbit, Strike, Return, Cooldown }

    class Sword
    {
        public Transform pivot;
        public State state = State.Orbit;
        public Enemy target;
        public float cooldown;
    }

    readonly List<Sword> _swords = new List<Sword>();
    float _angle;

    void Start()
    {
        BuildSwords();
    }

    void BuildSwords()
    {
        var bladeMat = new Material(Shader.Find("Standard"));
        bladeMat.color = new Color(0.55f, 0.95f, 1f);
        bladeMat.EnableKeyword("_EMISSION");
        bladeMat.SetColor("_EmissionColor", new Color(0.35f, 1.6f, 2.2f));

        var goldMat = new Material(Shader.Find("Standard"));
        goldMat.color = new Color(1f, 0.78f, 0.25f);

        var gripMat = new Material(Shader.Find("Standard"));
        gripMat.color = new Color(0.16f, 0.1f, 0.22f);

        for (int i = 0; i < swordCount; i++)
        {
            var pivot = new GameObject("Sword" + i);
            pivot.transform.SetParent(transform, false);

            // Blade: flat box, length along +Z, tip away from the pivot.
            var blade = GameObject.CreatePrimitive(PrimitiveType.Cube);
            blade.name = "Blade";
            blade.transform.SetParent(pivot.transform, false);
            blade.transform.localPosition = new Vector3(0f, 0f, 0.85f);
            blade.transform.localScale = new Vector3(0.1f, 0.3f, 1.6f);
            blade.GetComponent<MeshRenderer>().material = bladeMat;

            // Crossguard.
            var guard = GameObject.CreatePrimitive(PrimitiveType.Cube);
            guard.name = "Guard";
            guard.transform.SetParent(pivot.transform, false);
            guard.transform.localPosition = new Vector3(0f, 0f, 0.05f);
            guard.transform.localScale = new Vector3(0.5f, 0.14f, 0.1f);
            guard.GetComponent<MeshRenderer>().material = goldMat;

            // Grip: cylinder rotated so its length lies along Z.
            var grip = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            grip.name = "Grip";
            grip.transform.SetParent(pivot.transform, false);
            grip.transform.localPosition = new Vector3(0f, 0f, -0.22f);
            grip.transform.localScale = new Vector3(0.1f, 0.22f, 0.1f);
            grip.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            grip.GetComponent<MeshRenderer>().material = gripMat;

            _swords.Add(new Sword { pivot = pivot.transform });
        }
    }

    void Update()
    {
        if (_swords.Count == 0) return;
        _angle += orbitSpeedDeg * Time.deltaTime;

        for (int i = 0; i < _swords.Count; i++)
        {
            var s = _swords[i];
            Vector3 orbitPos = OrbitPosition(i);

            switch (s.state)
            {
                case State.Orbit:
                    s.pivot.position = orbitPos;
                    FaceDirection(s.pivot, TangentDirection(i));
                    Enemy target = Enemy.FindNearest(transform.position, strikeRange);
                    if (target != null)
                    {
                        s.target = target;
                        s.state = State.Strike;
                    }
                    break;

                case State.Strike:
                    if (s.target == null || !s.target.IsAlive)
                    {
                        s.state = State.Return;
                        break;
                    }
                    Vector3 targetPos = s.target.transform.position + Vector3.up * 0.2f;
                    FaceDirection(s.pivot, targetPos - s.pivot.position);
                    s.pivot.position = Vector3.MoveTowards(
                        s.pivot.position, targetPos, strikeSpeed * Time.deltaTime);
                    if (Vector3.Distance(s.pivot.position, targetPos) < 0.5f)
                    {
                        s.target.TakeDamage(damage);
                        s.state = State.Return;
                    }
                    break;

                case State.Return:
                    FaceDirection(s.pivot, orbitPos - s.pivot.position);
                    s.pivot.position = Vector3.MoveTowards(
                        s.pivot.position, orbitPos, returnSpeed * Time.deltaTime);
                    if (Vector3.Distance(s.pivot.position, orbitPos) < 0.2f)
                    {
                        s.state = State.Cooldown;
                        s.cooldown = relaunchDelay;
                    }
                    break;

                case State.Cooldown:
                    s.pivot.position = orbitPos;
                    FaceDirection(s.pivot, TangentDirection(i));
                    s.cooldown -= Time.deltaTime;
                    if (s.cooldown <= 0f) s.state = State.Orbit;
                    break;
            }
        }
    }

    Vector3 OrbitPosition(int i)
    {
        float a = (_angle + i * (360f / Mathf.Max(1, _swords.Count))) * Mathf.Deg2Rad;
        Vector3 ring = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * orbitRadius;
        return transform.position + ring + Vector3.up * 0.25f;
    }

    Vector3 TangentDirection(int i)
    {
        float a = (_angle + i * (360f / Mathf.Max(1, _swords.Count))) * Mathf.Deg2Rad;
        return new Vector3(-Mathf.Sin(a), 0f, Mathf.Cos(a));
    }

    static void FaceDirection(Transform t, Vector3 dir)
    {
        dir.y = 0f;
        if (dir.sqrMagnitude > 0.001f)
            t.rotation = Quaternion.LookRotation(dir.normalized);
    }
}
