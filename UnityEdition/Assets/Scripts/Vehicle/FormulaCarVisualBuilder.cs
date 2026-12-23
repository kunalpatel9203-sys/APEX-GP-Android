using UnityEngine;

/// <summary>
/// Builds an original, lightweight open-wheel formula car visual from procedural meshes.
/// Attach to the same root as FormulaCarController. Vehicle forward is local +Z.
/// This is a visual placeholder that can later be replaced by a custom licensed 3D model.
/// </summary>
[DisallowMultipleComponent]
public sealed class FormulaCarVisualBuilder : MonoBehaviour
{
    [Header("Appearance")]
    [SerializeField] private Color primaryColor = new Color(0.82f, 0.035f, 0.10f);
    [SerializeField] private Color accentColor = new Color(0.92f, 0.94f, 0.98f);
    [SerializeField] private Color carbonColor = new Color(0.035f, 0.045f, 0.06f);
    [SerializeField] private Color tyreColor = new Color(0.018f, 0.02f, 0.023f);
    [SerializeField] private bool buildOnAwake = true;

    private void Awake()
    {
        if (buildOnAwake && transform.Find("APEX_FormulaCar_Visual") == null)
            Build();
    }

    [ContextMenu("Build Formula Car Visual")]
    public void Build()
    {
        Transform old = transform.Find("APEX_FormulaCar_Visual");
        if (old != null) DestroyImmediate(old.gameObject);

        GameObject rootObject = new GameObject("APEX_FormulaCar_Visual");
        Transform root = rootObject.transform;
        root.SetParent(transform, false);

        Material body = MakeMaterial(primaryColor, 0.42f, 0.15f);
        Material accent = MakeMaterial(accentColor, 0.35f, 0.1f);
        Material carbon = MakeMaterial(carbonColor, 0.72f, 0.05f);
        Material tyre = MakeMaterial(tyreColor, 0.92f, 0f);
        Material metal = MakeMaterial(new Color(0.42f, 0.46f, 0.5f), 0.3f, 0.7f);
        Material glass = MakeMaterial(new Color(0.055f, 0.12f, 0.17f), 0.16f, 0.35f);

        // Main floor and tapered monocoque.
        Part(root, "Floor", PrimitiveType.Cube, new Vector3(0, 0.27f, -0.02f), new Vector3(1.48f, 0.10f, 2.55f), carbon);
        Part(root, "Sidepod_Left", PrimitiveType.Cube, new Vector3(-0.56f, 0.48f, -0.12f), new Vector3(0.42f, 0.38f, 1.22f), body);
        Part(root, "Sidepod_Right", PrimitiveType.Cube, new Vector3(0.56f, 0.48f, -0.12f), new Vector3(0.42f, 0.38f, 1.22f), body);
        Part(root, "EngineCover", PrimitiveType.Capsule, new Vector3(0, 0.58f, -0.62f), new Vector3(0.52f, 0.45f, 1.45f), body).transform.localRotation = Quaternion.Euler(90, 0, 0);

        Part(root, "CockpitTub", PrimitiveType.Cube, new Vector3(0, 0.48f, 0.52f), new Vector3(0.56f, 0.28f, 1.0f), carbon);
        Part(root, "CockpitOpening", PrimitiveType.Cylinder, new Vector3(0, 0.635f, 0.62f), new Vector3(0.36f, 0.018f, 0.49f), glass);
        Part(root, "DriverHelmet", PrimitiveType.Sphere, new Vector3(0, 0.82f, 0.45f), new Vector3(0.31f, 0.34f, 0.31f), accent);

        // Long tapered nose and front wing.
        Part(root, "Nose", PrimitiveType.Cube, new Vector3(0, 0.39f, 1.48f), new Vector3(0.32f, 0.20f, 1.22f), body);
        Part(root, "NoseTip", PrimitiveType.Sphere, new Vector3(0, 0.39f, 2.08f), new Vector3(0.23f, 0.15f, 0.36f), body);
        Part(root, "FrontWing_Main", PrimitiveType.Cube, new Vector3(0, 0.22f, 2.14f), new Vector3(2.05f, 0.09f, 0.48f), carbon);
        Part(root, "FrontWing_Flap", PrimitiveType.Cube, new Vector3(0, 0.34f, 2.02f), new Vector3(1.92f, 0.055f, 0.22f), accent);
        Part(root, "FrontWing_LeftEndplate", PrimitiveType.Cube, new Vector3(-0.98f, 0.30f, 2.12f), new Vector3(0.06f, 0.34f, 0.43f), body);
        Part(root, "FrontWing_RightEndplate", PrimitiveType.Cube, new Vector3(0.98f, 0.30f, 2.12f), new Vector3(0.06f, 0.34f, 0.43f), body);

        // Rear wing and supports.
        Part(root, "RearWing_Main", PrimitiveType.Cube, new Vector3(0, 1.02f, -1.55f), new Vector3(1.72f, 0.10f, 0.34f), carbon);
        Part(root, "RearWing_Flap", PrimitiveType.Cube, new Vector3(0, 1.19f, -1.56f), new Vector3(1.62f, 0.07f, 0.20f), accent);
        Part(root, "RearWing_LeftPlate", PrimitiveType.Cube, new Vector3(-0.84f, 1.05f, -1.55f), new Vector3(0.06f, 0.42f, 0.40f), body);
        Part(root, "RearWing_RightPlate", PrimitiveType.Cube, new Vector3(0.84f, 1.05f, -1.55f), new Vector3(0.06f, 0.42f, 0.40f), body);
        Part(root, "RearWing_Pillar", PrimitiveType.Cube, new Vector3(0, 0.84f, -1.39f), new Vector3(0.10f, 0.48f, 0.10f), metal);

        // Halo: curved-looking hoop approximated by three slim cylinders.
        Beam(root, "Halo_Left", new Vector3(-0.30f, 0.72f, 0.28f), new Vector3(-0.23f, 1.08f, 0.65f), 0.035f, carbon);
        Beam(root, "Halo_Right", new Vector3(0.30f, 0.72f, 0.28f), new Vector3(0.23f, 1.08f, 0.65f), 0.035f, carbon);
        Beam(root, "Halo_Crossbar", new Vector3(-0.23f, 1.08f, 0.65f), new Vector3(0.23f, 1.08f, 0.65f), 0.035f, carbon);
        Beam(root, "Halo_FrontLeg", new Vector3(0, 0.72f, 0.82f), new Vector3(0, 1.08f, 0.65f), 0.035f, carbon);

        // Four tyres and metallic hubs. Wheels are visual only; assign WheelCollider visuals separately.
        Wheel(root, "FrontLeft", new Vector3(-0.82f, 0.34f, 1.12f), tyre, metal);
        Wheel(root, "FrontRight", new Vector3(0.82f, 0.34f, 1.12f), tyre, metal);
        Wheel(root, "RearLeft", new Vector3(-0.84f, 0.34f, -1.08f), tyre, metal);
        Wheel(root, "RearRight", new Vector3(0.84f, 0.34f, -1.08f), tyre, metal);

        // Simple suspension wishbones.
        Beam(root, "FrontWishboneL1", new Vector3(-0.28f, 0.37f, 0.76f), new Vector3(-0.90f, 0.40f, 1.12f), 0.025f, metal);
        Beam(root, "FrontWishboneL2", new Vector3(-0.28f, 0.37f, 1.36f), new Vector3(-0.90f, 0.40f, 1.12f), 0.025f, metal);
        Beam(root, "FrontWishboneR1", new Vector3(0.28f, 0.37f, 0.76f), new Vector3(0.90f, 0.40f, 1.12f), 0.025f, metal);
        Beam(root, "FrontWishboneR2", new Vector3(0.28f, 0.37f, 1.36f), new Vector3(0.90f, 0.40f, 1.12f), 0.025f, metal);
        Beam(root, "RearWishboneL", new Vector3(-0.28f, 0.40f, -0.62f), new Vector3(-0.94f, 0.43f, -1.05f), 0.03f, metal);
        Beam(root, "RearWishboneR", new Vector3(0.28f, 0.40f, -0.62f), new Vector3(0.94f, 0.43f, -1.05f), 0.03f, metal);

        // Small original accent stripe.
        Part(root, "TopStripe", PrimitiveType.Cube, new Vector3(0, 0.79f, -0.45f), new Vector3(0.10f, 0.018f, 1.05f), accent);
    }

    private static GameObject Part(Transform parent, string partName, PrimitiveType type, Vector3 position, Vector3 scale, Material material)
    {
        GameObject part = GameObject.CreatePrimitive(type);
        part.name = partName;
        part.transform.SetParent(parent, false);
        part.transform.localPosition = position;
        part.transform.localScale = scale;
        Renderer renderer = part.GetComponent<Renderer>();
        renderer.sharedMaterial = material;
        Collider collider = part.GetComponent<Collider>();
        if (collider != null) Destroy(collider);
        return part;
    }

    private static void Wheel(Transform parent, string name, Vector3 position, Material tyre, Material hub)
    {
        GameObject pivotObject = new GameObject(name + "_WheelVisual");
        Transform pivot = pivotObject.transform;
        pivot.SetParent(parent, false);
        pivot.localPosition = position;

        GameObject wheel = Part(pivot, name + "_Tyre", PrimitiveType.Cylinder, Vector3.zero, new Vector3(0.34f, 0.16f, 0.34f), tyre);
        wheel.transform.localRotation = Quaternion.Euler(0, 0, 90);
        GameObject rim = Part(pivot, name + "_Hub", PrimitiveType.Cylinder, new Vector3(0, 0, 0.012f), new Vector3(0.17f, 0.17f, 0.17f), hub);
        rim.transform.localRotation = Quaternion.Euler(0, 0, 90);
    }

    private static void Beam(Transform parent, string name, Vector3 start, Vector3 end, float thickness, Material material)
    {
        Vector3 delta = end - start;
        GameObject beam = Part(parent, name, PrimitiveType.Cylinder, (start + end) * 0.5f, new Vector3(thickness, delta.magnitude * 0.5f, thickness), material);
        beam.transform.localRotation = Quaternion.FromToRotation(Vector3.up, delta.normalized);
    }

    private static Material MakeMaterial(Color color, float smoothness, float metallic)
    {
        Shader shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null) shader = Shader.Find("Standard");
        Material material = new Material(shader);
        material.color = color;
        if (material.HasProperty("_Smoothness")) material.SetFloat("_Smoothness", smoothness);
        if (material.HasProperty("_Metallic")) material.SetFloat("_Metallic", metallic);
        return material;
    }
}
