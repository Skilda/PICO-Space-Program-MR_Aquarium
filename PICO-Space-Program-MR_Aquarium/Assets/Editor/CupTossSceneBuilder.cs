using UnityEditor;
using UnityEditor.Build;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.SpatialTracking;
using Unity.XR.CoreUtils;
using TMPro;
using CupToss;

/// <summary>
/// Builds the Cup Toss smoke-app scene inside the existing project and saves it
/// as Assets/Scenes/SampleScene.unity. Run in batch mode:
///   Unity.exe -batchmode -quit -projectPath &lt;project&gt; -executeMethod CupTossSceneBuilder.BuildAll
/// </summary>
public static class CupTossSceneBuilder
{
    private const string ScenePath = "Assets/Scenes/SampleScene.unity";

    [MenuItem("CupToss/Build Cup Toss Scene")]
    public static void BuildAll()
    {
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        BuildLighting();
        var cam = BuildXrOrigin();
        var table = BuildTable();
        var cups = BuildCups(table.transform);
        var ball = BuildBall();
        var panel = BuildPanel();
        var manager = BuildGameManager(ball, cups, panel);

        // Keep one camera only.
        foreach (var old in Object.FindObjectsByType<Camera>(FindObjectsSortMode.None))
        {
            if (old != cam)
            {
                Object.DestroyImmediate(old.gameObject);
            }
        }

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene, ScenePath);

        EditorBuildSettings.scenes = new[]
        {
            new EditorBuildSettingsScene(ScenePath, true)
        };

        PlayerSettings.productName = "CupToss";
        PlayerSettings.companyName = "PICO Space Program";

        // The PICO OS 6 SDK compiles its whole runtime behind ENABLE_PICO_XR_SDK.
        foreach (var group in new[] { BuildTargetGroup.Android, BuildTargetGroup.Standalone })
        {
            var symbols = PlayerSettings.GetScriptingDefineSymbols(NamedBuildTarget.FromBuildTargetGroup(group));
            if (!symbols.Contains("ENABLE_PICO_XR_SDK"))
            {
                PlayerSettings.SetScriptingDefineSymbols(NamedBuildTarget.FromBuildTargetGroup(group),
                    (symbols + ";ENABLE_PICO_XR_SDK").TrimStart(';'));
            }
        }
        try
        {
            EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Android, BuildTarget.Android);
        }
        catch (System.Exception e)
        {
            Debug.LogWarning("[CupToss] Build-target switch skipped: " + e.Message);
        }

        AssetDatabase.SaveAssets();
        Debug.Log("[CupToss] Scene built and saved to " + ScenePath);
    }

    private static void BuildLighting()
    {
        var lightGo = new GameObject("Directional Light");
        var light = lightGo.AddComponent<Light>();
        light.type = LightType.Directional;
        lightGo.transform.rotation = Quaternion.Euler(50f, -30f, 0f);
    }

    private static Camera BuildXrOrigin()
    {
        var originGo = new GameObject("XR Origin");
        var origin = originGo.AddComponent<XROrigin>();

        var offsetGo = new GameObject("Camera Offset");
        offsetGo.transform.SetParent(originGo.transform, false);
        offsetGo.transform.localPosition = new Vector3(0f, 1.6f, 0f);
        origin.CameraFloorOffsetObject = offsetGo;

        var camGo = new GameObject("Main Camera");
        camGo.tag = "MainCamera";
        camGo.transform.SetParent(offsetGo.transform, false);
        var cam = camGo.AddComponent<Camera>();
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.02f, 0.02f, 0.03f);
        cam.nearClipPlane = 0.05f;
        origin.Camera = cam;

        var driver = camGo.AddComponent<TrackedPoseDriver>();
        driver.SetPoseSource(TrackedPoseDriver.DeviceType.GenericXRController, TrackedPoseDriver.TrackedPose.Head);
        driver.trackingType = TrackedPoseDriver.TrackingType.RotationAndPosition;
        driver.updateType = TrackedPoseDriver.UpdateType.UpdateAndBeforeRender;

        return cam;
    }

    private static GameObject BuildTable()
    {
        var table = GameObject.CreatePrimitive(PrimitiveType.Cube);
        table.name = "Table";
        table.transform.position = new Vector3(0f, 0.75f, -0.35f);
        table.transform.localScale = new Vector3(1.2f, 0.05f, 0.7f);
        SetMaterial(table, new Color(0.45f, 0.32f, 0.2f));

        var floor = GameObject.CreatePrimitive(PrimitiveType.Plane);
        floor.name = "Floor";
        floor.transform.position = Vector3.zero;
        floor.transform.localScale = new Vector3(10f, 1f, 10f);
        SetMaterial(floor, new Color(0.25f, 0.25f, 0.28f));
        return table;
    }

    private static Cup[] BuildCups(Transform table)
    {
        // Six bright cups in a 3-2-1 pyramid on the table top (y = 0.775).
        Vector3[] offsets =
        {
            new Vector3(-0.12f, 0.06f, -0.25f), new Vector3(0f, 0.06f, -0.25f), new Vector3(0.12f, 0.06f, -0.25f),
            new Vector3(-0.06f, 0.06f, -0.10f), new Vector3(0.06f, 0.06f, -0.10f),
            new Vector3(0f, 0.06f, 0.05f),
        };
        Color[] colors =
        {
            Color.red, Color.yellow, new Color(1f, 0.5f, 0f),
            Color.green, Color.cyan, Color.magenta,
        };

        var tablePos = table.position;
        var cups = new Cup[6];
        for (int i = 0; i < 6; i++)
        {
            var cupGo = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            cupGo.name = "Cup_" + (i + 1);
            cupGo.transform.SetParent(table, true);
            cupGo.transform.position = tablePos + offsets[i];
            cupGo.transform.localScale = new Vector3(0.1f, 0.12f, 0.1f); // diameter 0.1, height 0.12
            SetMaterial(cupGo, colors[i]);
            var rb = cupGo.AddComponent<Rigidbody>();
            rb.mass = 0.15f;
            var cup = cupGo.AddComponent<Cup>();
            cups[i] = cup;
        }
        return cups;
    }

    private static ThrowableBall BuildBall()
    {
        var ballGo = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        ballGo.name = "Ball";
        ballGo.transform.position = new Vector3(0f, 1.0f, 0.15f);
        ballGo.transform.localScale = Vector3.one * 0.09f; // diameter 9 cm
        SetMaterial(ballGo, new Color(0.95f, 0.85f, 0.3f));
        var rb = ballGo.AddComponent<Rigidbody>();
        rb.mass = 0.1f;
        var ball = ballGo.AddComponent<ThrowableBall>();
        ball.SpawnPoint = ballGo.transform.position;
        return ball;
    }

    private static CupTossPanel BuildPanel()
    {
        var panelGo = new GameObject("CupTossPanel");
        // Front edge of the table, tilted slightly toward the player standing at +Z.
        panelGo.transform.position = new Vector3(0f, 0.95f, -0.02f);
        panelGo.transform.rotation = Quaternion.Euler(20f, 180f, 0f);

        var canvas = panelGo.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.WorldSpace;
        var rt = panelGo.GetComponent<RectTransform>();
        rt.sizeDelta = new Vector2(0.6f, 0.36f);
        panelGo.AddComponent<GraphicRaycaster>();

        var bg = panelGo.AddComponent<Image>();
        bg.color = new Color(0f, 0f, 0f, 0.55f);

        var instruction = CreateText(panelGo.transform, "Instruction", new Vector2(0.58f, 0.09f),
            new Vector2(0f, 0.115f), 0.022f, TextAlignmentOptions.Center);
        var score = CreateText(panelGo.transform, "Score", new Vector2(0.58f, 0.07f),
            new Vector2(0f, 0.03f), 0.03f, TextAlignmentOptions.Center);
        var win = CreateText(panelGo.transform, "Win", new Vector2(0.58f, 0.08f),
            new Vector2(0f, -0.06f), 0.032f, TextAlignmentOptions.Center);
        win.color = new Color(1f, 0.85f, 0.2f);

        var reset = CreateButton(panelGo.transform, "ResetButton", "Reset",
            new Vector2(0.18f, 0.07f), new Vector2(-0.20f, -0.115f));
        var newBall = CreateButton(panelGo.transform, "NewBallButton", "New Ball",
            new Vector2(0.18f, 0.07f), new Vector2(0f, -0.115f));
        var assist = CreateButton(panelGo.transform, "AssistButton", "Assist: OFF",
            new Vector2(0.18f, 0.07f), new Vector2(0.20f, -0.115f));

        var panel = panelGo.AddComponent<CupTossPanel>();
        panel.instructionText = instruction;
        panel.scoreText = score;
        panel.winText = win;
        panel.resetButton = reset;
        panel.newBallButton = newBall;
        panel.assistButton = assist;
        return panel;
    }

    private static CupTossGame BuildGameManager(ThrowableBall ball, Cup[] cups, CupTossPanel panel)
    {
        foreach (var cup in cups)
        {
            cup.Game = null; // wired after manager exists
        }
        var go = new GameObject("GameManager");
        var game = go.AddComponent<CupTossGame>();
        go.AddComponent<PassthroughEnabler>();
        game.ball = ball;
        game.cups = cups;
        game.panel = panel;
        panel.game = game;
        foreach (var cup in cups)
        {
            cup.Game = game;
        }
        return game;
    }

    private static TextMeshProUGUI CreateText(Transform parent, string name, Vector2 size, Vector2 pos,
        float fontSize, TextAlignmentOptions align)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        var rt = go.AddComponent<RectTransform>();
        rt.sizeDelta = size;
        rt.anchoredPosition = pos;
        var text = go.AddComponent<TextMeshProUGUI>();
        text.fontSize = fontSize;
        text.alignment = align;
        text.color = Color.white;
        text.text = name;
        return text;
    }

    private static Button CreateButton(Transform parent, string name, string label, Vector2 size, Vector2 pos)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        var rt = go.AddComponent<RectTransform>();
        rt.sizeDelta = size;
        rt.anchoredPosition = pos;
        var image = go.AddComponent<Image>();
        image.color = new Color(0.15f, 0.35f, 0.75f);
        var button = go.AddComponent<Button>();
        var col = go.AddComponent<BoxCollider>();
        col.size = new Vector3(size.x, size.y, 0.03f);

        var textGo = new GameObject("Label");
        textGo.transform.SetParent(go.transform, false);
        var trt = textGo.AddComponent<RectTransform>();
        trt.sizeDelta = size;
        trt.anchoredPosition = Vector2.zero;
        var text = textGo.AddComponent<TextMeshProUGUI>();
        text.text = label;
        text.fontSize = 0.03f;
        text.alignment = TextAlignmentOptions.Center;
        text.color = Color.white;
        return button;
    }

    private static void SetMaterial(GameObject go, Color color)
    {
        var renderer = go.GetComponent<Renderer>();
        if (renderer == null)
        {
            return;
        }
        var shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null)
        {
            shader = Shader.Find("Standard");
        }
        var mat = new Material(shader);
        mat.color = color;
        renderer.sharedMaterial = mat;
    }
}
