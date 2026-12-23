using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// Creates a self-contained oval test circuit, player car, chase camera and
/// touch controls at runtime. Add this component to an empty scene GameObject.
/// Intended as a first integration sandbox, not a finished licensed circuit.
/// </summary>
public sealed class APEXDrivingSceneBootstrap : MonoBehaviour
{
    [Header("Test circuit")]
    [SerializeField, Min(8f)] private float trackRadiusX = 65f;
    [SerializeField, Min(8f)] private float trackRadiusZ = 38f;
    [SerializeField, Min(4f)] private float roadWidth = 13f;
    [SerializeField, Range(48, 256)] private int trackSegments = 128;
    [SerializeField] private bool buildOnStart = true;

    private Material asphalt;
    private Material grass;
    private Material kerb;
    private Material barrier;

    private void Start()
    {
        if (buildOnStart) BuildDrivingScene();
    }

    [ContextMenu("Build APEX Driving Test Scene")]
    public void BuildDrivingScene()
    {
        if (GameObject.Find("APEX_Runtime_Track") != null) return;
        asphalt = MakeMaterial(new Color(0.12f, 0.13f, 0.15f));
        grass = MakeMaterial(new Color(0.12f, 0.28f, 0.14f));
        kerb = MakeMaterial(new Color(0.88f, 0.12f, 0.12f));
        barrier = MakeMaterial(new Color(0.72f, 0.75f, 0.78f));

        BuildTrack();
        FormulaCarController car = BuildPlayerCar();
        BuildAIOpponents();
        BuildCamera(car.transform);
        BuildTouchUI(car);
    }

    private void BuildTrack()
    {
        GameObject root = new GameObject("APEX_Runtime_Track");
        root.transform.SetParent(transform, false);

        GameObject ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
        ground.name = "Grass_Infield";
        ground.transform.SetParent(root.transform, false);
        ground.transform.localScale = new Vector3(22f, 1f, 14f);
        ground.GetComponent<Renderer>().sharedMaterial = grass;

        int count = Mathf.Max(48, trackSegments);
        Vector3[] vertices = new Vector3[count * 2];
        Vector2[] uv = new Vector2[vertices.Length];
        int[] triangles = new int[count * 6];
        for (int i = 0; i < count; i++)
        {
            float a = i * Mathf.PI * 2f / count;
            Vector3 center = new Vector3(Mathf.Sin(a) * trackRadiusX, 0.08f, Mathf.Cos(a) * trackRadiusZ);
            Vector3 outward = new Vector3(Mathf.Sin(a) / trackRadiusX, 0f, Mathf.Cos(a) / trackRadiusZ).normalized;
            vertices[i * 2] = center - outward * roadWidth * 0.5f;
            vertices[i * 2 + 1] = center + outward * roadWidth * 0.5f;
            uv[i * 2] = new Vector2(0f, i / (float)count * 12f);
            uv[i * 2 + 1] = new Vector2(1f, i / (float)count * 12f);
            int next = (i + 1) % count;
            int t = i * 6;
            triangles[t] = i * 2; triangles[t + 1] = i * 2 + 1; triangles[t + 2] = next * 2;
            triangles[t + 3] = i * 2 + 1; triangles[t + 4] = next * 2 + 1; triangles[t + 5] = next * 2;
        }

        Mesh mesh = new Mesh { name = "APEX_Oval_Asphalt" };
        mesh.vertices = vertices;
        mesh.uv = uv;
        mesh.triangles = triangles;
        mesh.RecalculateNormals();
        GameObject road = new GameObject("Asphalt_Road");
        road.transform.SetParent(root.transform, false);
        MeshFilter filter = road.AddComponent<MeshFilter>();
        filter.sharedMesh = mesh;
        MeshRenderer renderer = road.AddComponent<MeshRenderer>();
        renderer.sharedMaterial = asphalt;
        MeshCollider collider = road.AddComponent<MeshCollider>();
        collider.sharedMesh = mesh;

        // Outer/inner low barriers: a readable test-track boundary.
        for (int i = 0; i < count; i += 2)
        {
            float a = i * Mathf.PI * 2f / count;
            Vector3 outward = new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a));
            Vector3 center = new Vector3(Mathf.Sin(a) * trackRadiusX, 0.48f, Mathf.Cos(a) * trackRadiusZ);
            AddBarrier(root.transform, center + outward * (roadWidth * 0.5f + 2.2f), a);
            AddBarrier(root.transform, center - outward * (roadWidth * 0.5f + 2.2f), a);
        }

        // Starting/finish stripe across the road at the front straight.
        GameObject line = GameObject.CreatePrimitive(PrimitiveType.Cube);
        line.name = "Start_Finish_Line";
        line.transform.SetParent(root.transform, false);
        line.transform.position = new Vector3(0f, 0.13f, trackRadiusZ);
        line.transform.localScale = new Vector3(0.28f, 0.025f, roadWidth);
        line.GetComponent<Renderer>().sharedMaterial = kerb;
        Destroy(line.GetComponent<Collider>());
    }

    private void AddBarrier(Transform parent, Vector3 position, float angle)
    {
        GameObject block = GameObject.CreatePrimitive(PrimitiveType.Cube);
        block.name = "Safety_Barrier";
        block.transform.SetParent(parent, false);
        block.transform.position = position;
        block.transform.rotation = Quaternion.Euler(0f, angle * Mathf.Rad2Deg, 0f);
        block.transform.localScale = new Vector3(1.8f, 0.9f, 0.45f);
        block.GetComponent<Renderer>().sharedMaterial = barrier;
    }

    private void BuildAIOpponents()
    {
        const int pathCount = 64;
        Vector3[] racingLine = new Vector3[pathCount];
        for (int i = 0; i < pathCount; i++)
        {
            float angle = i * Mathf.PI * 2f / pathCount;
            racingLine[i] = new Vector3(Mathf.Sin(angle) * trackRadiusX, 0.1f, Mathf.Cos(angle) * trackRadiusZ);
        }

        float[] startAngles = { 0.48f, 1.02f, 1.56f, 2.10f };
        for (int i = 0; i < startAngles.Length; i++)
        {
            float angle = startAngles[i];
            Vector3 radial = new Vector3(Mathf.Sin(angle), 0f, Mathf.Cos(angle)).normalized;
            Vector3 position = new Vector3(Mathf.Sin(angle) * trackRadiusX, 0.1f,
                Mathf.Cos(angle) * trackRadiusZ) + radial * (i % 2 == 0 ? -1.8f : 1.8f);
            Vector3 tangent = new Vector3(Mathf.Cos(angle) * trackRadiusX, 0f,
                -Mathf.Sin(angle) * trackRadiusZ).normalized;

            GameObject opponent = new GameObject("APEX_AI_Opponent_" + (i + 1));
            opponent.transform.position = position;
            opponent.transform.rotation = Quaternion.LookRotation(tangent, Vector3.up);
            Rigidbody body = opponent.AddComponent<Rigidbody>();
            body.mass = 790f;
            body.drag = 0.015f;
            body.angularDrag = 0.5f;
            body.interpolation = RigidbodyInterpolation.Interpolate;
            body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            BoxCollider chassis = opponent.AddComponent<BoxCollider>();
            chassis.center = new Vector3(0f, 0.38f, -0.05f);
            chassis.size = new Vector3(1.35f, 0.55f, 3.1f);

            WheelCollider fl = MakeWheel(opponent.transform, "WheelCollider_FL", -0.82f, 0.34f, 1.12f);
            WheelCollider fr = MakeWheel(opponent.transform, "WheelCollider_FR", 0.82f, 0.34f, 1.12f);
            WheelCollider rl = MakeWheel(opponent.transform, "WheelCollider_RL", -0.84f, 0.34f, -1.08f);
            WheelCollider rr = MakeWheel(opponent.transform, "WheelCollider_RR", 0.84f, 0.34f, -1.08f);
            FormulaCarController controller = opponent.AddComponent<FormulaCarController>();
            controller.ConfigureWheelColliders(fl, fr, rl, rr);
            opponent.AddComponent<FormulaCarVisualBuilder>();
            FormulaAIOpponent ai = opponent.AddComponent<FormulaAIOpponent>();
            int startIndex = Mathf.RoundToInt(angle / (Mathf.PI * 2f) * pathCount);
            ai.Configure(controller, racingLine, startIndex);
            FormulaRaceProgress aiRace = opponent.AddComponent<FormulaRaceProgress>();
            aiRace.Configure(new Vector3(0f, 0f, trackRadiusZ), Vector3.right, 5);
        }
    }

    private FormulaCarController BuildPlayerCar()
    {
        GameObject car = new GameObject("APEX_Player_Formula_Car");
        car.transform.position = new Vector3(-7f, 0.1f, trackRadiusZ);
        car.transform.rotation = Quaternion.Euler(0f, 90f, 0f);

        Rigidbody body = car.AddComponent<Rigidbody>();
        body.mass = 790f;
        body.drag = 0.015f;
        body.angularDrag = 0.5f;
        body.interpolation = RigidbodyInterpolation.Interpolate;
        body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;

        BoxCollider chassis = car.AddComponent<BoxCollider>();
        chassis.center = new Vector3(0f, 0.38f, -0.05f);
        chassis.size = new Vector3(1.35f, 0.55f, 3.1f);

        WheelCollider fl = MakeWheel(car.transform, "WheelCollider_FL", -0.82f, 0.34f, 1.12f);
        WheelCollider fr = MakeWheel(car.transform, "WheelCollider_FR", 0.82f, 0.34f, 1.12f);
        WheelCollider rl = MakeWheel(car.transform, "WheelCollider_RL", -0.84f, 0.34f, -1.08f);
        WheelCollider rr = MakeWheel(car.transform, "WheelCollider_RR", 0.84f, 0.34f, -1.08f);

        FormulaCarController controller = car.AddComponent<FormulaCarController>();
        controller.ConfigureWheelColliders(fl, fr, rl, rr);
        FormulaRaceProgress raceProgress = car.AddComponent<FormulaRaceProgress>();
        raceProgress.Configure(new Vector3(0f, 0f, trackRadiusZ), Vector3.right, 5);
        car.AddComponent<FormulaCarVisualBuilder>();
        return controller;
    }

    private static WheelCollider MakeWheel(Transform parent, string name, float x, float y, float z)
    {
        GameObject obj = new GameObject(name);
        obj.transform.SetParent(parent, false);
        obj.transform.localPosition = new Vector3(x, y, z);
        WheelCollider wheel = obj.AddComponent<WheelCollider>();
        wheel.radius = 0.34f;
        wheel.suspensionDistance = 0.16f;
        JointSpring spring = wheel.suspensionSpring;
        spring.spring = 42000f;
        spring.damper = 5600f;
        spring.targetPosition = 0.5f;
        wheel.suspensionSpring = spring;
        wheel.mass = 14f;
        wheel.wheelDampingRate = 0.35f;
        wheel.forceAppPointDistance = 0.12f;
        // More physics substeps help keep the tyre contact stable at racing speed.
        wheel.ConfigureVehicleSubsteps(5f, 12, 15);
        WheelFrictionCurve forward = wheel.forwardFriction;
        forward.extremumSlip = 0.35f;
        forward.extremumValue = 1.15f;
        forward.asymptoteSlip = 0.8f;
        forward.asymptoteValue = 0.85f;
        forward.stiffness = 1.15f;
        wheel.forwardFriction = forward;
        WheelFrictionCurve sideways = wheel.sidewaysFriction;
        sideways.extremumSlip = 0.22f;
        sideways.extremumValue = 1.2f;
        sideways.asymptoteSlip = 0.55f;
        sideways.asymptoteValue = 0.9f;
        sideways.stiffness = 1.15f;
        wheel.sidewaysFriction = sideways;
        return wheel;
    }

    private void BuildCamera(Transform target)
    {
        Camera camera = Camera.main;
        if (camera == null)
        {
            GameObject cameraObject = new GameObject("Main Camera");
            cameraObject.tag = "MainCamera";
            camera = cameraObject.AddComponent<Camera>();
            cameraObject.AddComponent<AudioListener>();
        }
        camera.fieldOfView = 64f;
        FormulaChaseCamera follow = camera.GetComponent<FormulaChaseCamera>();
        if (follow == null) follow = camera.gameObject.AddComponent<FormulaChaseCamera>();
        follow.SetTarget(target);
    }

    private void BuildTouchUI(FormulaCarController car)
    {
        if (FindObjectOfType<EventSystem>() == null)
        {
            GameObject eventObject = new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
        }

        GameObject canvasObject = new GameObject("APEX_Mobile_Race_UI", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        Canvas canvas = canvasObject.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);

        CreateTouchButton(canvas.transform, car, "BRAKE", MobileDriveButton.InputKind.Brake,
            new Vector2(0.79f, 0.12f), new Vector2(0.12f, 0.18f), new Color(0.75f, 0.12f, 0.12f, 0.78f));
        CreateTouchButton(canvas.transform, car, "THROTTLE", MobileDriveButton.InputKind.Throttle,
            new Vector2(0.92f, 0.12f), new Vector2(0.12f, 0.18f), new Color(0.12f, 0.62f, 0.2f, 0.82f));
        CreateTouchButton(canvas.transform, car, "UP", MobileDriveButton.InputKind.ShiftUp,
            new Vector2(0.91f, 0.34f), new Vector2(0.07f, 0.09f), new Color(0.12f, 0.25f, 0.55f, 0.82f));
        CreateTouchButton(canvas.transform, car, "DOWN", MobileDriveButton.InputKind.ShiftDown,
            new Vector2(0.82f, 0.34f), new Vector2(0.07f, 0.09f), new Color(0.12f, 0.25f, 0.55f, 0.82f));

        GameObject pad = CreatePanel(canvas.transform, "STEERING_PAD", new Vector2(0.14f, 0.15f),
            new Vector2(0.24f, 0.25f), new Color(0.12f, 0.16f, 0.22f, 0.34f));
        MobileSteeringPad steering = pad.AddComponent<MobileSteeringPad>();
        steering.Configure(car);

        GameObject hud = CreatePanel(canvas.transform, "TELEMETRY_PANEL", new Vector2(0.5f, 0.92f),
            new Vector2(0.36f, 0.09f), new Color(0.02f, 0.03f, 0.05f, 0.62f));
        Text readout = hud.AddComponent<Text>();
        readout.font = Resources.GetBuiltinResource<Font>("Arial.ttf");
        readout.fontSize = 26;
        readout.alignment = TextAnchor.MiddleCenter;
        readout.color = Color.white;
        FormulaTelemetryHUD telemetry = hud.AddComponent<FormulaTelemetryHUD>();
        telemetry.Configure(car, readout);
    }

    private static void CreateTouchButton(Transform parent, FormulaCarController car, string label,
        MobileDriveButton.InputKind kind, Vector2 anchor, Vector2 size, Color color)
    {
        GameObject button = CreatePanel(parent, label + "_BUTTON", anchor, size, color);
        button.AddComponent<MobileDriveButton>().Configure(car, kind);
        Text text = new GameObject("Label", typeof(RectTransform), typeof(Text)).GetComponent<Text>();
        text.transform.SetParent(button.transform, false);
        text.font = Resources.GetBuiltinResource<Font>("Arial.ttf");
        text.text = label;
        text.fontSize = 24;
        text.alignment = TextAnchor.MiddleCenter;
        text.color = Color.white;
        RectTransform rect = text.rectTransform;
        rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero; rect.offsetMax = Vector2.zero;
    }

    private static GameObject CreatePanel(Transform parent, string name, Vector2 anchor, Vector2 size, Color color)
    {
        GameObject panel = new GameObject(name, typeof(RectTransform), typeof(Image));
        panel.transform.SetParent(parent, false);
        RectTransform rect = panel.GetComponent<RectTransform>();
        rect.anchorMin = anchor; rect.anchorMax = anchor;
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.sizeDelta = new Vector2(size.x * 1920f, size.y * 1080f);
        rect.anchoredPosition = Vector2.zero;
        Image image = panel.GetComponent<Image>();
        image.color = color;
        image.raycastTarget = true;
        return panel;
    }

    private static Material MakeMaterial(Color color)
    {
        Shader shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null) shader = Shader.Find("Standard");
        Material material = new Material(shader);
        material.color = color;
        return material;
    }
}