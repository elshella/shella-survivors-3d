using System;
using System.Collections.Generic;
using UnityEngine;

// Chases the player on the XZ plane, deals contact damage, and dies through
// its Health component. Keeps a static registry of live enemies so weapons
// (OrbitingSwords) can find targets without physics queries.
// Pool-friendly: death is reported through DespawnCallback and the spawner
// deactivates + recycles the instance instead of destroying it.
public class Enemy : MonoBehaviour
{
    public float moveSpeed = 2.6f;
    public float contactDamage = 8f;
    public float contactRange = 1.35f;
    public float contactCooldown = 0.8f;
    public int xpReward = 1;

    public static readonly List<Enemy> Active = new List<Enemy>();

    // Set by the spawner on every pooled instance it creates.
    public Action<Enemy> DespawnCallback;

    Health _health;
    Transform _target;
    Health _targetHealth;
    float _nextHitTime;

    public bool IsAlive => _health != null && _health.IsAlive;

    void Awake()
    {
        _health = GetComponent<Health>();
        if (_health == null) _health = gameObject.AddComponent<Health>();
        _health.OnDamaged += HandleDamaged;
        _health.OnDied += HandleDeath;
        EnsurePlaceholderVisual();
    }

    void OnEnable()
    {
        if (!Active.Contains(this)) Active.Add(this);
    }

    void OnDisable()
    {
        Active.Remove(this);
    }

    public void SetTarget(Transform target)
    {
        _target = target;
        _targetHealth = target != null ? target.GetComponent<Health>() : null;
    }

    // Called by the spawner right before activation. Safe to call before
    // Awake has run on a fresh clone (fetches Health lazily).
    public void ResetForSpawn()
    {
        if (_health == null) _health = GetComponent<Health>();
        if (_health != null) _health.ResetHealth();
        _nextHitTime = 0f;
    }

    void Update()
    {
        if (!IsAlive || _target == null) return;

        Vector3 to = _target.position - transform.position;
        to.y = 0f;
        float dist = to.magnitude;

        if (dist > contactRange)
        {
            transform.position += to.normalized * moveSpeed * Time.deltaTime;
            if (to.sqrMagnitude > 0.001f)
                transform.rotation = Quaternion.LookRotation(to);
        }
        else if (Time.time >= _nextHitTime && _targetHealth != null)
        {
            _targetHealth.TakeDamage(contactDamage);
            _nextHitTime = Time.time + contactCooldown;
        }

        Vector3 p = transform.position;
        p.y = 1f;
        transform.position = p;
    }

    public void TakeDamage(float amount)
    {
        if (_health != null) _health.TakeDamage(amount);
    }

    void HandleDamaged(float amount)
    {
        if (DamageNumbers.Instance != null)
            DamageNumbers.Instance.Spawn(transform.position + Vector3.up * 1.7f, amount);
    }

    void HandleDeath()
    {
        if (GameManager.Instance != null)
        {
            GameManager.Instance.AddKill();
            GameManager.Instance.AddXP(xpReward);
        }
        if (DespawnCallback != null) DespawnCallback(this);
        else Destroy(gameObject);
    }

    void EnsurePlaceholderVisual()
    {
        if (GetComponent<MeshRenderer>() != null || GetComponentInChildren<MeshRenderer>() != null) return;
        var body = GameObject.CreatePrimitive(PrimitiveType.Capsule);
        body.name = "EnemyBody";
        body.transform.SetParent(transform, false);
        body.transform.localPosition = Vector3.zero;
        var mat = new Material(Shader.Find("Standard"));
        mat.color = new Color(0.75f, 0.2f, 0.25f);
        body.GetComponent<MeshRenderer>().material = mat;
    }

    // Nearest living enemy to a point, on the XZ plane. Used by the swords.
    public static Enemy FindNearest(Vector3 from, float maxDistance)
    {
        Enemy best = null;
        float bestSq = maxDistance * maxDistance;
        for (int i = 0; i < Active.Count; i++)
        {
            var e = Active[i];
            if (e == null || !e.IsAlive) continue;
            Vector3 d = e.transform.position - from;
            d.y = 0f;
            float sq = d.sqrMagnitude;
            if (sq < bestSq)
            {
                bestSq = sq;
                best = e;
            }
        }
        return best;
    }
}
