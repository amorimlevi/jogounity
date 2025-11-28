using UnityEngine;

public class EnvironmentManager : MonoBehaviour
{
    public static EnvironmentManager Instance;

    [Header("Settings")]
    public int gridSize = 10;
    public float tileSize = 1.0f;
    public Color color1 = new Color(0.15f, 0.15f, 0.25f); // Dark Slate Blue
    public Color color2 = new Color(0.2f, 0.2f, 0.3f); // Lighter Slate Blue
    
    private GameObject floorObject;

    void Awake()
    {
        Instance = this;
    }

    void Start()
    {
        SetupFloor();
    }

    public void SetupFloor()
    {
        // 1. Try to find existing floor
        // Checks for "Floor", "Ground", "Plane", or any object with "Arena" in the name
        floorObject = GameObject.Find("Floor");
        if (floorObject == null) floorObject = GameObject.Find("Ground");
        if (floorObject == null) floorObject = GameObject.Find("Plane");
        if (floorObject == null) floorObject = GameObject.Find("Arena");
        if (floorObject == null) floorObject = GameObject.Find("Map");

        // 2. If found, just return (User made their own map!)
        if (floorObject != null)
        {
            Debug.Log("[EnvironmentManager] Mapa encontrado: " + floorObject.name + ". Não gerarei o chão automático.");
            return;
        }

        // 3. If not found, create one
        if (floorObject == null)
        {
            floorObject = GameObject.CreatePrimitive(PrimitiveType.Plane);
            floorObject.name = "Auto_Generated_Floor";
            floorObject.transform.localScale = new Vector3(5, 1, 5); // 50x50 units approx
            floorObject.transform.position = Vector3.zero;
        }

        // 3. Generate Texture
        Texture2D texture = GenerateGridTexture();

        // 4. Apply Material
        Renderer renderer = floorObject.GetComponent<Renderer>();
        if (renderer != null)
        {
            // Create a new material instance to avoid modifying assets on disk
            Material floorMat = new Material(Shader.Find("Standard"));
            floorMat.mainTexture = texture;
            floorMat.SetFloat("_Glossiness", 0.2f); // Not too shiny
            floorMat.SetFloat("_Metallic", 0.0f);
            
            renderer.material = floorMat;
            
            // Fix scaling if needed (Standard Plane is 10x10 units)
            // We want the texture to tile
            float scaleX = floorObject.transform.localScale.x * 10;
            float scaleY = floorObject.transform.localScale.z * 10;
            floorMat.mainTextureScale = new Vector2(scaleX / 2.0f, scaleY / 2.0f); // Adjust tiling
        }
    }

    Texture2D GenerateGridTexture()
    {
        int resolution = 256;
        Texture2D tex = new Texture2D(resolution, resolution);
        tex.filterMode = FilterMode.Trilinear;
        tex.wrapMode = TextureWrapMode.Repeat;

        Color[] cols = new Color[resolution * resolution];
        int checkerSize = resolution / 4;

        for (int y = 0; y < resolution; y++)
        {
            for (int x = 0; x < resolution; x++)
            {
                // Checkerboard pattern
                bool isColor1 = ((x / checkerSize) + (y / checkerSize)) % 2 == 0;
                
                // Add some noise or gradient for detail (optional, keeping simple for now)
                cols[y * resolution + x] = isColor1 ? color1 : color2;
                
                // Add a border line
                if (x % checkerSize < 2 || y % checkerSize < 2)
                {
                     cols[y * resolution + x] = Color.black * 0.5f;
                }
            }
        }

        tex.SetPixels(cols);
        tex.Apply();
        return tex;
    }
}
