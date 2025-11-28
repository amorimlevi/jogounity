using UnityEngine;
using UnityEditor;

public class MeasureTool : EditorWindow
{
    [MenuItem("Tools/Medir Centro da Selecao")]
    static void MeasureSelection()
    {
        if (Selection.gameObjects.Length == 0)
        {
            Debug.LogWarning("Selecione um ou mais objetos para medir!");
            return;
        }

        Bounds bounds = new Bounds();
        bool hasBounds = false;

        foreach (GameObject go in Selection.gameObjects)
        {
            Renderer[] renderers = go.GetComponentsInChildren<Renderer>();
            foreach (Renderer r in renderers)
            {
                if (!hasBounds)
                {
                    bounds = r.bounds;
                    hasBounds = true;
                }
                else
                {
                    bounds.Encapsulate(r.bounds);
                }
            }
        }

        if (hasBounds)
        {
            string message = $"CENTRO: {bounds.center}\nTAMANHO: {bounds.size}\nMIN: {bounds.min} | MAX: {bounds.max}";
            Debug.Log($"<color=green>--- MEDIÇÃO CONCLUÍDA ---</color>\n{message}");

            // Cria um objeto temporário visual
            GameObject visualizer = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            visualizer.name = "DEBUG_CENTER_POINT";
            visualizer.transform.position = bounds.center;
            visualizer.transform.localScale = Vector3.one * 0.5f; // 50cm
            
            Material mat = visualizer.GetComponent<MeshRenderer>().sharedMaterial;
            if(mat != null) 
            {
                mat.color = Color.red;
            }

            // Opcional: Desenha a caixa
            /*
            GameObject cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
            cube.name = "Bounds_Vis";
            cube.transform.SetParent(visualizer.transform);
            cube.transform.localPosition = Vector3.zero;
            cube.transform.localScale = bounds.size;
            DestroyImmediate(cube.GetComponent<Collider>()); // Remove colisão pra não atrapalhar
            */

            // Foca a câmera da Scene View no objeto
            SceneView.lastActiveSceneView.FrameSelected();
            
            // Seleciona o objeto criado para o usuário ver os valores no Transform
            Selection.activeGameObject = visualizer;
            EditorGUIUtility.PingObject(visualizer);
        }
        else
        {
            Debug.LogWarning("Os objetos selecionados não possuem Renderers (MeshRenderer, SkinnedMeshRenderer, etc) para medir.");
        }
    }
}
