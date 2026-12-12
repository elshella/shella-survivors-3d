using System.Collections.Generic;
using System.Globalization;
using TMPro;
using UnityEngine;

// Pooled world-space damage text (TextMeshPro). Numbers rise, fade out and
// billboard toward the camera. Values are formatted the way the reference
// videos show them: 950, 853K, 3.88M, 1.2B.
// The pool is built lazily on first use, so nothing is spawned into the
// scene while the scene builder runs in the editor.
public class DamageNumbers : MonoBehaviour
{
    public static DamageNumbers Instance;

    public TMP_FontAsset font;
    public int poolSize = 48;
    public float lifetime = 0.9f;
    public float riseSpeed = 1.7f;
    public float fontSize = 7f;

    class Entry
    {
        public TextMeshPro text;
        public Transform tr;
        public float age;
        public bool active;
    }

    readonly List<Entry> _pool = new List<Entry>();

    void Awake()
    {
        Instance = this;
    }

    void EnsurePool()
    {
        if (_pool.Count > 0) return;
        for (int i = 0; i < poolSize; i++) _pool.Add(CreateEntry());
    }

    Entry CreateEntry()
    {
        var go = new GameObject("DamageNumber");
        go.transform.SetParent(transform, false);
        var tmp = go.AddComponent<TextMeshPro>();
        if (font != null) tmp.font = font;
        tmp.fontSize = fontSize;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.color = Color.white;
        go.SetActive(false);
        return new Entry { text = tmp, tr = go.transform, age = 0f, active = false };
    }

    public void Spawn(Vector3 worldPos, float amount)
    {
        Spawn(worldPos, amount, Color.white, 1f);
    }

    public void Spawn(Vector3 worldPos, float amount, Color color, float scale)
    {
        EnsurePool();
        Entry e = null;
        for (int i = 0; i < _pool.Count; i++)
        {
            if (!_pool[i].active) { e = _pool[i]; break; }
        }
        if (e == null) e = _pool[0]; // pool exhausted: steal the oldest slot

        e.active = true;
        e.age = 0f;
        e.tr.position = worldPos + new Vector3(
            Random.Range(-0.3f, 0.3f), 0f, Random.Range(-0.3f, 0.3f));
        e.tr.localScale = Vector3.one * scale;
        e.text.text = Format(amount);
        Color c = color;
        c.a = 1f;
        e.text.color = c;
        e.text.gameObject.SetActive(true);
    }

    void Update()
    {
        if (_pool.Count == 0) return;
        var cam = Camera.main;
        for (int i = 0; i < _pool.Count; i++)
        {
            var e = _pool[i];
            if (!e.active) continue;
            e.age += Time.deltaTime;
            if (e.age >= lifetime)
            {
                e.active = false;
                e.text.gameObject.SetActive(false);
                continue;
            }
            e.tr.position += Vector3.up * riseSpeed * Time.deltaTime;
            if (cam != null) e.tr.rotation = cam.transform.rotation;
            Color c = e.text.color;
            c.a = 1f - (e.age / lifetime);
            e.text.color = c;
        }
    }

    public static string Format(float value)
    {
        if (value >= 1000000000f) return (value / 1000000000f).ToString("0.##", CultureInfo.InvariantCulture) + "B";
        if (value >= 1000000f) return (value / 1000000f).ToString("0.##", CultureInfo.InvariantCulture) + "M";
        if (value >= 1000f) return (value / 1000f).ToString("0.##", CultureInfo.InvariantCulture) + "K";
        return Mathf.RoundToInt(value).ToString(CultureInfo.InvariantCulture);
    }
}
