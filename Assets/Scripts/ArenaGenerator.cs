using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
#endif

public class ArenaGenerator : MonoBehaviour
{
    [Header("Prefabs")]
    public GameObject floorPrefab;
    public GameObject wallStraightPrefab;
    public GameObject wallCornerPrefab;

    [Header("Settings")]
    public int width = 10;
    public int length = 10;
    public float tileSize = 2.0f; // Tamanho de cada bloco (geralmente 2m nos assets do Kenney)

    [Header("Container")]
    public Transform container; // Onde os blocos serão agrupados

    public void GenerateArena()
    {
        // Limpa arena anterior se existir
        if (container != null)
        {
            // Destroi filhos (suporte para Edit Mode e Play Mode)
            int childCount = container.childCount;
            for (int i = childCount - 1; i >= 0; i--)
            {
                DestroyImmediate(container.GetChild(i).gameObject);
            }
        }
        else
        {
            // Cria container se não existir
            GameObject go = new GameObject("Arena_Container");
            go.transform.SetParent(transform);
            go.transform.localPosition = Vector3.zero;
            container = go.transform;
        }

        // Ajuste para centralizar a arena na posição deste objeto
        float offsetX = (width * tileSize) / 2.0f - (tileSize / 2.0f);
        float offsetZ = (length * tileSize) / 2.0f - (tileSize / 2.0f);

        for (int x = 0; x < width; x++)
        {
            for (int z = 0; z < length; z++)
            {
                Vector3 pos = new Vector3(x * tileSize - offsetX, 0, z * tileSize - offsetZ);
                
                // Posição relativa ao gerador
                pos += transform.position;

                // 1. Cria o CHÃO em tudo
                SpawnPiece(floorPrefab, pos, Quaternion.identity, "Floor");

                // 2. Cria as PAREDES nas bordas
                bool isLeft = (x == 0);
                bool isRight = (x == width - 1);
                bool isBottom = (z == 0);
                bool isTop = (z == length - 1);

                if (isLeft || isRight || isBottom || isTop)
                {
                    // Cantos
                    if (isLeft && isTop) SpawnPiece(wallCornerPrefab, pos, Quaternion.Euler(0, 90, 0), "Corner");
                    else if (isRight && isTop) SpawnPiece(wallCornerPrefab, pos, Quaternion.Euler(0, 180, 0), "Corner");
                    else if (isRight && isBottom) SpawnPiece(wallCornerPrefab, pos, Quaternion.Euler(0, 270, 0), "Corner");
                    else if (isLeft && isBottom) SpawnPiece(wallCornerPrefab, pos, Quaternion.Euler(0, 0, 0), "Corner");
                    
                    // Paredes Retas
                    else if (isTop) SpawnPiece(wallStraightPrefab, pos, Quaternion.Euler(0, 180, 0), "Wall");
                    else if (isBottom) SpawnPiece(wallStraightPrefab, pos, Quaternion.Euler(0, 0, 0), "Wall");
                    else if (isLeft) SpawnPiece(wallStraightPrefab, pos, Quaternion.Euler(0, 90, 0), "Wall");
                    else if (isRight) SpawnPiece(wallStraightPrefab, pos, Quaternion.Euler(0, 270, 0), "Wall");
                }
            }
        }
    }

    void SpawnPiece(GameObject prefab, Vector3 pos, Quaternion rot, string namePrefix)
    {
        if (prefab == null) return;
        
        GameObject obj = null;
        
        #if UNITY_EDITOR
        // Usa PrefabUtility para manter o link com o prefab original (melhor para performance e edição)
        obj = (GameObject)PrefabUtility.InstantiatePrefab(prefab, container);
        obj.transform.position = pos;
        obj.transform.rotation = rot;
        #else
        obj = Instantiate(prefab, pos, rot, container);
        #endif
        
        // Marca como estático para NavMesh
        obj.isStatic = true;
    }
}

// Editor Customizado para aparecer o botão no Inspector
#if UNITY_EDITOR
[CustomEditor(typeof(ArenaGenerator))]
public class ArenaGeneratorEditor : Editor
{
    public override void OnInspectorGUI()
    {
        DrawDefaultInspector();

        ArenaGenerator script = (ArenaGenerator)target;
        
        GUILayout.Space(10);
        
        if (GUILayout.Button("GERAR ARENA", GUILayout.Height(40)))
        {
            script.GenerateArena();
        }
    }
}
#endif
