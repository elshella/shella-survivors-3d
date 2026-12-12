using System.Collections.Generic;
using UnityEngine;

// Spawns enemies on a ring around the player, faster and faster as the run
// goes on. Instances are pooled: dead enemies are deactivated by their
// DespawnCallback and handed out again instead of being re-instantiated.
public class EnemySpawner : MonoBehaviour
{
    public Transform player;
    public GameObject enemyTemplate;
    public float spawnRadius = 17f;
    public float startInterval = 1.1f;
    public float minInterval = 0.22f;
    public float rampSeconds = 240f;
    public int maxAlive = 70;

    readonly List<Enemy> _pool = new List<Enemy>();
    float _timer;
    float _elapsed;

    void Update()
    {
        if (player == null) return;
        _elapsed += Time.deltaTime;
        _timer -= Time.deltaTime;

        float interval = Mathf.Lerp(startInterval, minInterval, Mathf.Clamp01(_elapsed / rampSeconds));
        if (_timer <= 0f && Enemy.Active.Count < maxAlive)
        {
            Spawn();
            _timer = interval;
        }
    }

    void Spawn()
    {
        Enemy e = GetFromPool();
        float a = Random.Range(0f, Mathf.PI * 2f);
        Vector3 pos = player.position + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * spawnRadius;
        pos.y = 1f;
        e.transform.position = pos;
        e.SetTarget(player);
        e.ResetForSpawn();
        e.gameObject.SetActive(true);
    }

    Enemy GetFromPool()
    {
        for (int i = 0; i < _pool.Count; i++)
        {
            if (!_pool[i].gameObject.activeSelf)
            {
                Enemy pooled = _pool[i];
                _pool.RemoveAt(i);
                return pooled;
            }
        }
        var go = Instantiate(Template(), Vector3.zero, Quaternion.identity);
        var enemy = go.GetComponent<Enemy>();
        enemy.DespawnCallback = Recycle;
        return enemy;
    }

    void Recycle(Enemy e)
    {
        e.gameObject.SetActive(false);
        if (!_pool.Contains(e)) _pool.Add(e);
    }

    // The scene builder normally supplies a template. If it did not, build
    // one on the spot so the spawner is self-sufficient in any scene.
    GameObject Template()
    {
        if (enemyTemplate != null) return enemyTemplate;
        var go = GameObject.CreatePrimitive(PrimitiveType.Capsule);
        go.name = "EnemyTemplateAuto";
        go.AddComponent<Health>();
        go.AddComponent<Enemy>();
        go.SetActive(false);
        enemyTemplate = go;
        return go;
    }
}
