#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class MarionetteSceneBuilder
{
    [MenuItem("Tools/PuppetShow/Build Marionette Scene")]
    public static void BuildScene()
    {
        var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);

        // 1. Physics 2D 설정
        Physics2D.velocityIterations = 12;
        Physics2D.positionIterations = 12;

        int puppetLayer = EnsureLayer("Puppet");
        if (puppetLayer >= 0)
        {
            Physics2D.IgnoreLayerCollision(puppetLayer, puppetLayer, true);
        }
        else
        {
            puppetLayer = 0;
            Debug.LogWarning("Puppet 레이어를 자동 생성하지 못했습니다. Project Settings > Tags and Layers에서 수동으로 추가해 주세요.");
        }

        Sprite unitSprite = CreateUnitSprite();

        // 2. 바닥 (Floor)
        var floor = CreateBoxPart("Floor", new Vector2(0f, -4.2f), new Vector2(16f, 0.8f),
            new Color(0.25f, 0.25f, 0.28f), 0, RigidbodyType2D.Static, 1f, 0f, 0f, 0f, unitSprite);

        // 3. 상단 조종대 (ControlBar)
        var controlBarGo = CreateBoxPart("ControlBar", new Vector2(0f, 3.8f), new Vector2(7.5f, 0.25f),
            new Color(0.55f, 0.35f, 0.2f), 0, RigidbodyType2D.Kinematic, 1f, 0f, 0f, 0f, unitSprite);
        var controlBarRb = controlBarGo.GetComponent<Rigidbody2D>();

        // 4. 몸통 (Torso) - 묵직한 중심축
        var torsoGo = CreateBoxPart("Torso", new Vector2(0f, 0.4f), new Vector2(0.9f, 1.5f),
            new Color(0.25f, 0.55f, 0.85f), puppetLayer, RigidbodyType2D.Dynamic,
            mass: 8.0f, linearDamping: 0.6f, angularDamping: 3.5f, gravityScale: 1.8f, unitSprite);
        var torsoRb = torsoGo.GetComponent<Rigidbody2D>();

        // 5. 머리 (Head) + 기본 실 (DistanceJoint2D)
        var headGo = CreateBoxPart("Head", new Vector2(0f, 1.65f), new Vector2(0.75f, 0.75f),
            new Color(0.95f, 0.8f, 0.65f), puppetLayer, RigidbodyType2D.Dynamic,
            mass: 1.5f, linearDamping: 0.5f, angularDamping: 3.5f, gravityScale: 1.5f, unitSprite);
        var headRb = headGo.GetComponent<Rigidbody2D>();
        AddHinge(headGo, torsoRb, new Vector2(0f, -0.45f));

        var headString = headGo.AddComponent<DistanceJoint2D>();
        headString.connectedBody = controlBarRb;
        headString.autoConfigureConnectedAnchor = false;
        headString.autoConfigureDistance = false;
        headString.maxDistanceOnly = true;
        headString.connectedAnchor = Vector2.zero;
        headString.distance = Vector2.Distance(controlBarGo.transform.position, headGo.transform.position);

        // 6. 팔 (왼팔 / 오른팔) - 빠르게 복귀하되(낮은 linearDamping + 높은 중력) 잔진동만 억제
        BuildLimb("LeftUpperArm", "LeftForeArm", torsoRb,
            new Vector2(-0.62f, 0.62f), new Vector2(-0.62f, -0.05f),
            new Vector2(0.26f, 0.75f), new Vector2(0.22f, 0.70f),
            new Vector2(0f, 0.45f), new Vector2(0f, 0.45f),
            upperMass: 1.0f, lowerMass: 0.7f, linearDamping: 0.4f, angularDamping: 3.0f, gravityScale: 2.2f,
            new Color(0.9f, 0.45f, 0.4f), puppetLayer, unitSprite);

        BuildLimb("RightUpperArm", "RightForeArm", torsoRb,
            new Vector2(0.62f, 0.62f), new Vector2(0.62f, -0.05f),
            new Vector2(0.26f, 0.75f), new Vector2(0.22f, 0.70f),
            new Vector2(0f, 0.45f), new Vector2(0f, 0.45f),
            upperMass: 1.0f, lowerMass: 0.7f, linearDamping: 0.4f, angularDamping: 3.0f, gravityScale: 2.2f,
            new Color(0.9f, 0.45f, 0.4f), puppetLayer, unitSprite);

        // 7. 다리 (왼다리 / 오른다리) - 빠르게 아래로 뚝 떨어져 자리잡도록 높은 중력 + 적당한 회전 감쇠
        BuildLimb("LeftThigh", "LeftShin", torsoRb,
            new Vector2(-0.28f, -0.75f), new Vector2(-0.28f, -1.60f),
            new Vector2(0.32f, 0.90f), new Vector2(0.26f, 0.90f),
            new Vector2(0f, 0.45f), new Vector2(0f, 0.45f),
            upperMass: 2.0f, lowerMass: 1.8f, linearDamping: 0.5f, angularDamping: 4.0f, gravityScale: 2.8f,
            new Color(0.35f, 0.7f, 0.5f), puppetLayer, unitSprite);

        BuildLimb("RightThigh", "RightShin", torsoRb,
            new Vector2(0.28f, -0.75f), new Vector2(0.28f, -1.60f),
            new Vector2(0.32f, 0.90f), new Vector2(0.26f, 0.90f),
            new Vector2(0f, 0.45f), new Vector2(0f, 0.45f),
            upperMass: 2.0f, lowerMass: 1.8f, linearDamping: 0.5f, angularDamping: 4.0f, gravityScale: 2.8f,
            new Color(0.35f, 0.7f, 0.5f), puppetLayer, unitSprite);

        // 8. MarionetteController & ExaggerationGauge 오브젝트
        var controllerGo = new GameObject("MarionetteController");
        var controller = controllerGo.AddComponent<MarionetteController>();
        controller.controlBar = controlBarRb;
        controller.headBody = headRb;

        var gauge = controllerGo.AddComponent<ExaggerationGauge>();
        controller.gauge = gauge;

        // 8-2. DialogueSystem 오브젝트 (EventBus + Runner)
        var dialogueGo = new GameObject("DialogueSystem");
        var eventBus = dialogueGo.AddComponent<DialogueEventBus>();
        var dialogueRunner = dialogueGo.AddComponent<DialogueRunner>();
        dialogueRunner.eventBus = eventBus;
        dialogueRunner.initialResourcePath = "Dialogues/stage1_intro";
        dialogueRunner.initialDialogue = AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/Resources/Dialogues/stage1_intro.json");

        controller.dialogueEventBus = eventBus;
        gauge.dialogueEventBus = eventBus;

        var smoothMover = controllerGo.AddComponent<MarionetteSmoothMover>();
        smoothMover.controller = controller;
        smoothMover.dialogueEventBus = eventBus;
        smoothMover.headBody = headRb;
        smoothMover.controlBar = controlBarRb;

        // 9. 씬 저장
        if (!AssetDatabase.IsValidFolder("Assets/Scenes"))
        {
            AssetDatabase.CreateFolder("Assets", "Scenes");
        }
        string scenePath = "Assets/Scenes/MarionetteScene.unity";
        EditorSceneManager.SaveScene(scene, scenePath);
        Debug.Log($"마리오네트 씬이 생성되었습니다: {scenePath}");
    }

    private static void BuildLimb(
        string upperName, string lowerName, Rigidbody2D torsoRb,
        Vector2 upperPos, Vector2 lowerPos,
        Vector2 upperSize, Vector2 lowerSize,
        Vector2 upperAnchor, Vector2 lowerAnchor,
        float upperMass, float lowerMass, float linearDamping, float angularDamping, float gravityScale,
        Color color, int layer, Sprite sprite)
    {
        var upper = CreateBoxPart(upperName, upperPos, upperSize, color, layer, RigidbodyType2D.Dynamic,
            upperMass, linearDamping, angularDamping, gravityScale, sprite);
        var upperRb = upper.GetComponent<Rigidbody2D>();
        AddHinge(upper, torsoRb, upperAnchor);

        var lower = CreateBoxPart(lowerName, lowerPos, lowerSize, color * 0.9f, layer, RigidbodyType2D.Dynamic,
            lowerMass, linearDamping, angularDamping, gravityScale, sprite);
        AddHinge(lower, upperRb, lowerAnchor);
    }

    private static GameObject CreateBoxPart(
        string name, Vector2 pos, Vector2 size, Color color, int layer,
        RigidbodyType2D bodyType, float mass, float linearDamping, float angularDamping, float gravityScale, Sprite sprite)
    {
        var go = new GameObject(name);
        go.layer = layer;
        go.transform.position = pos;
        go.transform.localScale = new Vector3(size.x, size.y, 1f);

        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.color = color;

        go.AddComponent<BoxCollider2D>();

        var rb = go.AddComponent<Rigidbody2D>();
        rb.bodyType = bodyType;
        if (bodyType == RigidbodyType2D.Dynamic)
        {
            rb.mass = mass;
            rb.linearDamping = linearDamping;
            rb.angularDamping = angularDamping;
            rb.gravityScale = gravityScale;
        }

        return go;
    }

    private static void AddHinge(
        GameObject child, Rigidbody2D connectedBody, Vector2 localAnchor,
        bool useLimits = false, float minAngle = 0f, float maxAngle = 0f)
    {
        var hinge = child.AddComponent<HingeJoint2D>();
        hinge.connectedBody = connectedBody;
        hinge.anchor = localAnchor;
        if (useLimits)
        {
            hinge.useLimits = true;
            hinge.limits = new JointAngleLimits2D { min = minAngle, max = maxAngle };
        }
    }

    private static Sprite CreateUnitSprite()
    {
        var tex = new Texture2D(4, 4);
        var pixels = new Color[16];
        for (int i = 0; i < pixels.Length; i++) pixels[i] = Color.white;
        tex.SetPixels(pixels);
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f), 4f);
    }

    private static int EnsureLayer(string layerName)
    {
        int existing = LayerMask.NameToLayer(layerName);
        if (existing >= 0) return existing;

        var tagManager = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
        var layersProp = tagManager.FindProperty("layers");
        for (int i = 8; i < layersProp.arraySize; i++)
        {
            var sp = layersProp.GetArrayElementAtIndex(i);
            if (string.IsNullOrEmpty(sp.stringValue))
            {
                sp.stringValue = layerName;
                tagManager.ApplyModifiedProperties();
                return i;
            }
        }
        return -1;
    }
}
#endif
