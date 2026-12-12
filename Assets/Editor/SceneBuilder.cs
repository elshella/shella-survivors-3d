#if UNITY_EDITOR
using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Generates the ENTIRE Main scene from code — underwater-feel ground, light,
// tilted top-down camera, player with swords, enemy spawner, HUD canvas with
// joystick — so no human ever needs to open the Unity Editor.
// Invoked by BuildScript on the CI machine, or by hand via the menu
// "Shella > Build Main Scene". Also callable headless:
//   Unity -batchmode -quit -executeMethod SceneBuilder.BuildMainScene
public static class SceneBuilder
{
    public const string ScenePath = "Assets/Scenes/Main.unity";

    class HudRefs
    {
        public TextMeshProUGUI timer;
        public TextMeshProUGUI kills;
        public TextMeshProUGUI level;
        public Image xpFill;
        public VirtualJoystick joystick;
    }

    [MenuItem("Shella/Build Main Scene")]
    public static void BuildMainSceneMenu()
    {
        BuildMainScene();
    }

    public static void BuildMainScene()
    {
        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        BuildEnvironment();
        GameObject player = BuildPlayer();
        TMP_FontAsset font = LoadTmpFont();
        BuildDamageNumbers(font);
        HudRefs hud = BuildHud(font);
        BuildSpawner(player);
        BuildCamera(player);
        WireGameManager(player, hud);

        Directory.CreateDirectory("Assets/Scenes");
        EditorSceneManager.SaveScene(scene, ScenePath);
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
        AssetDatabase.SaveAssets();
        Debug.Log("SceneBuilder: " + ScenePath + " generated from code OK");
    }

    // Deep-blue fog + a big glossy "water" plane = instant underwater mood
    // with nothing but built-in pipeline materials.
    static void BuildEnvironment()
    {
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.Linear;
        RenderSettings.fogColor = new Color(0.03f, 0.16f, 0.30f);
        RenderSettings.fogStartDistance = 25f;
        RenderSettings.fogEndDistance = 70f;
        RenderSettings.ambientLight = new Color(0.35f, 0.5f, 0.65f);

        var ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
        ground.name = "Ground";
        ground.transform.localScale = new Vector3(12f, 1f, 12f); // 120 x 120 m
        var water = new Material(Shader.Find("Standard"));
        water.name = "WaterPlaceholder";
        water.color = new Color(0.04f, 0.28f, 0.48f);
        water.SetFloat("_Glossiness", 0.85f);
        ground.GetComponent<MeshRenderer>().material = water;

        var lightGo = new GameObject("Directional Light");
        var light = lightGo.AddComponent<Light>();
        light.type = LightType.Directional;
        light.color = new Color(1f, 0.97f, 0.9f);
        light.intensity = 1.15f;
        lightGo.transform.rotation = Quaternion.Euler(52f, -35f, 0f);
    }

    static GameObject BuildPlayer()
    {
        var player = GameObject.CreatePrimitive(PrimitiveType.Capsule);
        player.name = "Player";
        player.transform.position = new Vector3(0f, 1f, 0f);

        var mat = new Material(Shader.Find("Standard"));
        mat.color = new Color(0.15f, 0.85f, 0.8f);
        player.GetComponent<MeshRenderer>().material = mat;

        var health = player.AddComponent<Health>();
        health.maxHp = 150f;
        player.AddComponent<PlayerController>();
        var swords = player.AddComponent<OrbitingSwords>();
        swords.swordCount = 3;
        return player;
    }

    static void BuildCamera(GameObject player)
    {
        var camGo = new GameObject("Main Camera");
        camGo.tag = "MainCamera";
        var cam = camGo.AddComponent<Camera>();
        cam.fieldOfView = 55f;
        cam.nearClipPlane = 0.3f;
        cam.farClipPlane = 120f;

        var follow = camGo.AddComponent<CameraFollow>();
        follow.target = player.transform;
        follow.offset = new Vector3(0f, 18f, -10f);
        camGo.transform.position = player.transform.position + follow.offset;
        camGo.transform.LookAt(player.transform.position + Vector3.up);
    }

    static void BuildDamageNumbers(TMP_FontAsset font)
    {
        var go = new GameObject("DamageNumbers");
        var dn = go.AddComponent<DamageNumbers>();
        dn.font = font;
    }

    static void BuildSpawner(GameObject player)
    {
        // Inactive template that the spawner clones. Stays in the scene.
        var template = GameObject.CreatePrimitive(PrimitiveType.Capsule);
        template.name = "EnemyTemplate";
        var mat = new Material(Shader.Find("Standard"));
        mat.color = new Color(0.75f, 0.2f, 0.25f);
        template.GetComponent<MeshRenderer>().material = mat;
        var hp = template.AddComponent<Health>();
        hp.maxHp = 60f;
        template.AddComponent<Enemy>();
        template.SetActive(false);

        var go = new GameObject("EnemySpawner");
        var spawner = go.AddComponent<EnemySpawner>();
        spawner.player = player.transform;
        spawner.enemyTemplate = template;
    }

    static void WireGameManager(GameObject player, HudRefs hud)
    {
        var go = new GameObject("GameManager");
        var gm = go.AddComponent<GameManager>();
        gm.timerText = hud.timer;
        gm.killsText = hud.kills;
        gm.levelText = hud.level;
        gm.xpBarFill = hud.xpFill;
        gm.playerHealth = player.GetComponent<Health>();
        player.GetComponent<PlayerController>().joystick = hud.joystick;
    }

    static HudRefs BuildHud(TMP_FontAsset font)
    {
        var refs = new HudRefs();

        var canvasGo = new GameObject("Canvas");
        canvasGo.AddComponent<RectTransform>();
        var canvas = canvasGo.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        var scaler = canvasGo.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1080f, 1920f); // portrait
        canvasGo.AddComponent<GraphicRaycaster>();

        var esGo = new GameObject("EventSystem");
        esGo.AddComponent<EventSystem>();
        esGo.AddComponent<StandaloneInputModule>();

        refs.timer = MakeText(canvasGo.transform, "TimerText", font, 44f,
            TextAlignmentOptions.Center, new Vector2(0.5f, 1f), new Vector2(0f, -56f), new Vector2(400f, 80f));
        refs.level = MakeText(canvasGo.transform, "LevelText", font, 40f,
            TextAlignmentOptions.Left, new Vector2(0f, 1f), new Vector2(40f, -56f), new Vector2(300f, 80f));
        refs.kills = MakeText(canvasGo.transform, "KillsText", font, 40f,
            TextAlignmentOptions.Right, new Vector2(1f, 1f), new Vector2(-40f, -56f), new Vector2(300f, 80f));

        refs.xpFill = MakeXpBar(canvasGo.transform);
        refs.joystick = MakeJoystick(canvasGo.transform);
        return refs;
    }

    static TextMeshProUGUI MakeText(Transform parent, string name, TMP_FontAsset font, float size,
        TextAlignmentOptions align, Vector2 anchor, Vector2 pos, Vector2 sizeDelta)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        var rt = go.AddComponent<RectTransform>();
        rt.anchorMin = anchor;
        rt.anchorMax = anchor;
        rt.pivot = anchor;
        rt.anchoredPosition = pos;
        rt.sizeDelta = sizeDelta;
        var tmp = go.AddComponent<TextMeshProUGUI>();
        if (font != null) tmp.font = font;
        tmp.fontSize = size;
        tmp.alignment = align;
        tmp.color = Color.white;
        tmp.text = "";
        return tmp;
    }

    // XP bar stretched across the very top: dark backing + green fill whose
    // fillAmount GameManager drives.
    static Image MakeXpBar(Transform parent)
    {
        var bgGo = new GameObject("XpBarBg");
        bgGo.transform.SetParent(parent, false);
        var bgRt = bgGo.AddComponent<RectTransform>();
        bgRt.anchorMin = new Vector2(0f, 1f);
        bgRt.anchorMax = new Vector2(1f, 1f);
        bgRt.offsetMin = new Vector2(16f, -36f);
        bgRt.offsetMax = new Vector2(-16f, -12f);
        var bgImg = bgGo.AddComponent<Image>();
        bgImg.color = new Color(0f, 0f, 0f, 0.45f);
        bgImg.raycastTarget = false;

        var fillGo = new GameObject("XpBarFill");
        fillGo.transform.SetParent(bgGo.transform, false);
        var fillRt = fillGo.AddComponent<RectTransform>();
        fillRt.anchorMin = Vector2.zero;
        fillRt.anchorMax = Vector2.one;
        fillRt.offsetMin = Vector2.zero;
        fillRt.offsetMax = Vector2.zero;
        var fillImg = fillGo.AddComponent<Image>();
        fillImg.color = new Color(0.35f, 0.9f, 0.45f);
        fillImg.type = Image.Type.Filled;
        fillImg.fillMethod = Image.FillMethod.Horizontal;
        fillImg.fillOrigin = 0;
        fillImg.raycastTarget = false;
        return fillImg;
    }

    static VirtualJoystick MakeJoystick(Transform parent)
    {
        var baseGo = new GameObject("JoystickBase");
        baseGo.transform.SetParent(parent, false);
        var baseRt = baseGo.AddComponent<RectTransform>();
        baseRt.anchorMin = new Vector2(0f, 0f);
        baseRt.anchorMax = new Vector2(0f, 0f);
        baseRt.pivot = new Vector2(0.5f, 0.5f);
        baseRt.anchoredPosition = new Vector2(190f, 210f);
        baseRt.sizeDelta = new Vector2(280f, 280f);
        var baseImg = baseGo.AddComponent<Image>();
        baseImg.color = new Color(1f, 1f, 1f, 0.18f);

        var handleGo = new GameObject("JoystickHandle");
        handleGo.transform.SetParent(baseGo.transform, false);
        var handleRt = handleGo.AddComponent<RectTransform>();
        handleRt.anchorMin = new Vector2(0.5f, 0.5f);
        handleRt.anchorMax = new Vector2(0.5f, 0.5f);
        handleRt.pivot = new Vector2(0.5f, 0.5f);
        handleRt.anchoredPosition = Vector2.zero;
        handleRt.sizeDelta = new Vector2(120f, 120f);
        var handleImg = handleGo.AddComponent<Image>();
        handleImg.color = new Color(1f, 1f, 1f, 0.45f);
        handleImg.raycastTarget = false; // drags must reach the base

        var joy = baseGo.AddComponent<VirtualJoystick>();
        joy.handle = handleRt;
        joy.radius = 90f;
        return joy;
    }

    // In Unity 6, TextMeshPro ships inside com.unity.ugui and its default
    // font (LiberationSans SDF) lives in the package, not the project.
    // Search the Packages folder so the exact package path does not matter.
    // If this returns null, TMP falls back to its settings default — which
    // needs the one-time "TMP Essential Resources" import (see BUILD-NOTES).
    static TMP_FontAsset LoadTmpFont()
    {
        string[] guids = AssetDatabase.FindAssets("LiberationSans SDF t:TMP_FontAsset", new[] { "Packages" });
        if (guids.Length > 0)
        {
            string path = AssetDatabase.GUIDToAssetPath(guids[0]);
            var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(path);
            if (font != null) return font;
        }
        Debug.LogWarning("SceneBuilder: LiberationSans SDF not found under Packages; TMP will use its default font settings.");
        return null;
    }
}
#endif
