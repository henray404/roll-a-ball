using TMPro;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;

// Membangun scene Roll-a-Ball lewat kode, mengikuti langkah tutorial Unity Learn.
public static class RollABallBuilder
{
    public static void ImportTmp()
    {
        AssetDatabase.importPackageCompleted += _ => EditorApplication.Exit(0);
        AssetDatabase.importPackageFailed += (_, e) => { Debug.LogError(e); EditorApplication.Exit(1); };
        AssetDatabase.ImportPackage("Packages/com.unity.ugui/Package Resources/TMP Essential Resources.unitypackage", false);
    }

    static Material Mat(string name, Color32 c, float smooth)
    {
        var m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
        m.SetColor("_BaseColor", c);
        m.SetFloat("_Metallic", 0f);
        m.SetFloat("_Smoothness", smooth);
        AssetDatabase.CreateAsset(m, $"Assets/Materials/{name}.mat");
        return m;
    }

    static void AddTag(string tag)
    {
        var so = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
        var tags = so.FindProperty("tags");
        for (int i = 0; i < tags.arraySize; i++)
            if (tags.GetArrayElementAtIndex(i).stringValue == tag) return;
        tags.InsertArrayElementAtIndex(tags.arraySize);
        tags.GetArrayElementAtIndex(tags.arraySize - 1).stringValue = tag;
        so.ApplyModifiedProperties();
        AssetDatabase.SaveAssets();
    }

    static GameObject Prim(PrimitiveType t, string name, Vector3 pos, Vector3 scale, Material m, Transform parent = null)
    {
        var go = GameObject.CreatePrimitive(t);
        go.name = name;
        go.transform.position = pos;
        go.transform.localScale = scale;
        go.GetComponent<Renderer>().sharedMaterial = m;
        if (parent) go.transform.SetParent(parent, true);
        return go;
    }

    static TextMeshProUGUI Text(string name, Transform canvas, string text, Vector2 anchor, Vector2 pos, Vector2 size, TextAlignmentOptions align)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(canvas, false);
        var t = go.AddComponent<TextMeshProUGUI>();
        t.text = text;
        t.alignment = align;
        var r = t.rectTransform;
        r.anchorMin = r.anchorMax = r.pivot = anchor;
        r.anchoredPosition = pos;
        r.sizeDelta = size;
        return t;
    }

    public static void Build()
    {
        foreach (var d in new[] { "Materials", "Prefabs" })
            if (!AssetDatabase.IsValidFolder("Assets/" + d)) AssetDatabase.CreateFolder("Assets", d);
        AddTag("PickUp");
        AddTag("Enemy");
        AddTag("PowerUp");

        const string scenePath = "Assets/Scenes/MiniGame.unity";
        AssetDatabase.DeleteAsset(scenePath);
        AssetDatabase.CopyAsset("Assets/Scenes/SampleScene.unity", scenePath);
        var scene = EditorSceneManager.OpenScene(scenePath);

        // Lesson 1: ground, player, light, materials
        var bg = Mat("Background", new Color32(130, 130, 130, 255), 0.25f);
        var playerMat = Mat("Player", new Color32(0, 220, 255, 255), 0.75f);
        var wallMat = Mat("Walls", new Color32(79, 79, 79, 255), 0.25f);
        var pickMat = Mat("PickUp", new Color32(255, 200, 0, 255), 0.25f);
        var enemyMat = Mat("Enemy", new Color32(200, 40, 40, 255), 0.25f);
        var dynMat = Mat("Dynamic Obstacle", new Color32(120, 80, 160, 255), 0.25f);
        var boostMat = Mat("PowerUp", new Color32(60, 220, 90, 255), 0.75f);

        var ground = Prim(PrimitiveType.Plane, "Ground", Vector3.zero, new Vector3(2, 1, 2), bg);
        var player = Prim(PrimitiveType.Sphere, "Player", new Vector3(0, 0.5f, 0), Vector3.one, playerMat);
        var light = Object.FindFirstObjectByType<Light>();
        light.color = Color.white;
        light.transform.rotation = Quaternion.Euler(50, 50, 0);

        // Lesson 2: movement
        player.AddComponent<Rigidbody>();
        var pi = player.AddComponent<PlayerInput>();
        pi.actions = AssetDatabase.LoadAssetAtPath<InputActionAsset>("Assets/InputSystem_Actions.inputactions");
        pi.defaultActionMap = "Player";
        pi.notificationBehavior = PlayerNotifications.SendMessages;
        var pc = player.AddComponent<PlayerController>();
        pc.speed = 10;
        pc.timeLimit = 60;

        // Lesson 3: camera
        var cam = Camera.main;
        cam.transform.SetPositionAndRotation(new Vector3(0, 10, -10), Quaternion.Euler(45, 0, 0));
        cam.gameObject.AddComponent<CameraController>().player = player;

        // Lesson 4: walls
        var walls = new GameObject("Walls").transform;
        Prim(PrimitiveType.Cube, "West Wall", new Vector3(-10, 1, 0), new Vector3(0.5f, 2, 20.5f), wallMat, walls);
        Prim(PrimitiveType.Cube, "East Wall", new Vector3(10, 1, 0), new Vector3(0.5f, 2, 20.5f), wallMat, walls);
        Prim(PrimitiveType.Cube, "North Wall", new Vector3(0, 1, 10), new Vector3(20.5f, 2, 0.5f), wallMat, walls);
        Prim(PrimitiveType.Cube, "South Wall", new Vector3(0, 1, -10), new Vector3(20.5f, 2, 0.5f), wallMat, walls);

        // Lesson 5-6: pickups
        var pick = Prim(PrimitiveType.Cube, "PickUp", new Vector3(0, 0.5f, 0), Vector3.one * 0.5f, pickMat);
        pick.transform.rotation = Quaternion.Euler(45, 45, 45);
        pick.tag = "PickUp";
        pick.GetComponent<BoxCollider>().isTrigger = true;
        var prb = pick.AddComponent<Rigidbody>();
        prb.useGravity = false;
        prb.isKinematic = true;
        pick.AddComponent<Rotator>();
        var pickPrefab = PrefabUtility.SaveAsPrefabAsset(pick, "Assets/Prefabs/PickUp.prefab");
        Object.DestroyImmediate(pick);
        var pickParent = new GameObject("PickUp Parent").transform;
        var spots = new[] {
            new Vector2(7, 7), new Vector2(-7, 7), new Vector2(7, -7), new Vector2(-7, -7),
            new Vector2(0, 7), new Vector2(0, -7), new Vector2(7, 0), new Vector2(-7, 0),
            new Vector2(3.5f, 3.5f), new Vector2(-3.5f, 3.5f), new Vector2(3.5f, -3.5f), new Vector2(-3.5f, -3.5f) };
        foreach (var s in spots)
        {
            var p = (GameObject)PrefabUtility.InstantiatePrefab(pickPrefab, pickParent);
            p.transform.position = new Vector3(s.x, 0.5f, s.y);
        }

        // Modifikasi: power-up kecepatan
        var boost = Prim(PrimitiveType.Cube, "SpeedPowerUp", new Vector3(0, 0.5f, 3.5f), Vector3.one * 0.6f, boostMat);
        boost.tag = "PowerUp";
        boost.GetComponent<BoxCollider>().isTrigger = true;
        var brb = boost.AddComponent<Rigidbody>();
        brb.useGravity = false;
        brb.isKinematic = true;
        boost.AddComponent<Rotator>();

        // Lesson 7: UI
        var canvasGo = new GameObject("Canvas", typeof(Canvas), typeof(UnityEngine.UI.CanvasScaler), typeof(UnityEngine.UI.GraphicRaycaster));
        canvasGo.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
        new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
        pc.countText = Text("CountText", canvasGo.transform, "Count Text", new Vector2(0, 1), new Vector2(10, -10), new Vector2(200, 50), TextAlignmentOptions.TopLeft);
        pc.timerText = Text("TimerText", canvasGo.transform, "Time: 60", new Vector2(1, 1), new Vector2(-10, -10), new Vector2(240, 100), TextAlignmentOptions.TopRight);
        var win = Text("WinText", canvasGo.transform, "You Win!", new Vector2(0.5f, 0.5f), new Vector2(0, 100), new Vector2(400, 100), TextAlignmentOptions.Center);
        win.color = Color.black;
        win.fontSize = 32;
        win.fontStyle = FontStyles.Bold;
        pc.winTextObject = win.gameObject;
        win.gameObject.AddComponent<RestartOnR>();

        // Lesson 8: static obstacles, NavMesh, enemy, dynamic obstacles
        Prim(PrimitiveType.Cube, "Obstacle 1", new Vector3(-3.5f, 0.5f, 0), new Vector3(4, 1, 1), wallMat, ground.transform);
        Prim(PrimitiveType.Cube, "Obstacle 2", new Vector3(3.5f, 0.5f, 0), new Vector3(1, 1, 4), wallMat, ground.transform);
        Prim(PrimitiveType.Cube, "Platform", new Vector3(0, 0.15f, -4.5f), new Vector3(3, 0.3f, 2), wallMat, ground.transform);
        var surface = ground.AddComponent<NavMeshSurface>();
        surface.collectObjects = CollectObjects.Children;
        surface.BuildNavMesh();
        if (!AssetDatabase.IsValidFolder("Assets/Scenes/MiniGame")) AssetDatabase.CreateFolder("Assets/Scenes", "MiniGame");
        AssetDatabase.CreateAsset(surface.navMeshData, "Assets/Scenes/MiniGame/NavMesh-Ground.asset");

        var enemy = new GameObject("Enemy");
        enemy.transform.position = new Vector3(-8, 0, 8);
        var agent = enemy.AddComponent<NavMeshAgent>();
        agent.speed = 3f;
        pc.enemyAgent = agent;
        enemy.AddComponent<EnemyMovement>().player = player.transform;
        var body = Prim(PrimitiveType.Cube, "EnemyBody", new Vector3(-8, 0.5f, 8), new Vector3(0.5f, 1, 0.5f), enemyMat, enemy.transform);
        body.tag = "Enemy";

        var dyn = Prim(PrimitiveType.Cube, "DynamicBox", new Vector3(0, 0.4f, 0), Vector3.one * 0.8f, dynMat);
        dyn.AddComponent<Rigidbody>().mass = 0.1f;
        dyn.AddComponent<NavMeshObstacle>().carving = true;
        var dynPrefab = PrefabUtility.SaveAsPrefabAsset(dyn, "Assets/Prefabs/DynamicBox.prefab");
        Object.DestroyImmediate(dyn);
        var dynParent = new GameObject("Dynamic Obstacles").transform;
        foreach (var s in new[] { new Vector2(-2, 5), new Vector2(5, 5.5f), new Vector2(-5, -5.5f), new Vector2(2, -7) })
        {
            var d = (GameObject)PrefabUtility.InstantiatePrefab(dynPrefab, dynParent);
            d.transform.position = new Vector3(s.x, 0.4f, s.y);
        }

        // Lesson 9: build settings
        PlayerSettings.productName = "Rollaball";
        PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(scenePath, true) };

        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
    }
}
