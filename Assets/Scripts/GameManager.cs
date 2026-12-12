using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Central run state: timer, kills, XP and levels. HUD references are wired
// by the scene builder and everything is null-checked, so the game logic
// also runs with no UI present. The player-death hook is subscribed in
// Start (not Awake) because the scene builder assigns playerHealth after
// AddComponent has already run Awake.
public class GameManager : MonoBehaviour
{
    public static GameManager Instance;

    public TextMeshProUGUI timerText;
    public TextMeshProUGUI killsText;
    public TextMeshProUGUI levelText;
    public Image xpBarFill;
    public Health playerHealth;

    public float Elapsed { get; private set; }
    public int Kills { get; private set; }
    public int Level { get; private set; } = 1;
    public int Xp { get; private set; }
    public int XpNext { get; private set; } = 5;
    public bool RunOver { get; private set; }

    void Awake()
    {
        Instance = this;
    }

    void Start()
    {
        if (playerHealth != null) playerHealth.OnDied += HandlePlayerDeath;
        RefreshHud();
    }

    void Update()
    {
        if (RunOver) return;
        Elapsed += Time.deltaTime;
        RefreshHud();
    }

    public void AddKill()
    {
        Kills++;
    }

    public void AddXP(int amount)
    {
        if (RunOver) return;
        Xp += amount;
        while (Xp >= XpNext)
        {
            Xp -= XpNext;
            Level++;
            XpNext = 5 + Level * 4;
            LevelUp();
        }
    }

    // STUB for a later milestone: a real choice UI replaces this. For now a
    // level-up pauses the game, logs three placeholder options and
    // auto-picks the first after a second, so the full loop
    // (pause -> choose -> resume) is already exercised end to end.
    void LevelUp()
    {
        string[] choices = { "Swords +1", "Damage +20%", "Speed +10%" };
        Debug.Log("[GameManager] LEVEL " + Level + "! Choose: " + string.Join(" / ", choices));
        StartCoroutine(AutoPick(choices[0]));
    }

    IEnumerator AutoPick(string picked)
    {
        Time.timeScale = 0f;
        yield return new WaitForSecondsRealtime(1.0f);
        Debug.Log("[GameManager] (stub) auto-picked: " + picked);
        if (!RunOver) Time.timeScale = 1f;
    }

    void HandlePlayerDeath()
    {
        RunOver = true;
        Time.timeScale = 0f;
        Debug.Log("[GameManager] GAME OVER - survived " + Elapsed.ToString("0.0")
            + "s, kills " + Kills + ", level " + Level);
    }

    void RefreshHud()
    {
        if (timerText != null)
        {
            int t = Mathf.FloorToInt(Elapsed);
            timerText.text = string.Format("{0:00}:{1:00}", t / 60, t % 60);
        }
        if (killsText != null) killsText.text = Kills.ToString();
        if (levelText != null) levelText.text = "Lv " + Level;
        if (xpBarFill != null) xpBarFill.fillAmount = XpNext > 0 ? (float)Xp / XpNext : 0f;
    }
}
