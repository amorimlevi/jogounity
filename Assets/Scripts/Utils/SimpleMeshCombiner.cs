using UnityEngine;
using System.Collections.Generic;

#if UNITY_EDITOR
using UnityEditor;
#endif

[RequireComponent(typeof(MeshFilter))]
[RequireComponent(typeof(MeshRenderer))]
public class SimpleMeshCombiner : MonoBehaviour
{
    public bool destroyOriginalObjects = false;

    public void CombineMeshes()
    {
        Quaternion oldRot = transform.rotation;
        Vector3 oldPos = transform.position;

        transform.rotation = Quaternion.identity;
        transform.position = Vector3.zero;

        MeshFilter[] meshFilters = GetComponentsInChildren<MeshFilter>();
        List<CombineInstance> combine = new List<CombineInstance>();

        // Material handling: this simple version assumes all objects use the same material
        // or takes the material from the first object found.
        Material sharedMaterial = null;

        int i = 0;
        while (i < meshFilters.Length)
        {
            if (meshFilters[i].gameObject == this.gameObject)
            {
                i++;
                continue;
            }

            // Get material
            if (sharedMaterial == null)
            {
                var renderer = meshFilters[i].GetComponent<Renderer>();
                if (renderer != null && renderer.sharedMaterial != null)
                {
                    sharedMaterial = renderer.sharedMaterial;
                }
            }

            CombineInstance ci = new CombineInstance();
            ci.mesh = meshFilters[i].sharedMesh;
            ci.transform = meshFilters[i].transform.localToWorldMatrix;
            // ci.transform = transform.worldToLocalMatrix * meshFilters[i].transform.localToWorldMatrix;
            
            combine.Add(ci);
            
            if(destroyOriginalObjects)
            {
                meshFilters[i].gameObject.SetActive(false);
            }
            
            i++;
        }

        MeshFilter myMeshFilter = GetComponent<MeshFilter>();
        myMeshFilter.mesh = new Mesh();
        myMeshFilter.mesh.CombineMeshes(combine.ToArray(), true, true); // true = merge submeshes (single material)
        
        // Optimize
        myMeshFilter.mesh.Optimize();
        myMeshFilter.mesh.RecalculateBounds();
        myMeshFilter.mesh.RecalculateNormals();
        
        // Apply material
        if (sharedMaterial != null)
        {
            GetComponent<MeshRenderer>().sharedMaterial = sharedMaterial;
        }
        else
        {
             Debug.LogWarning("Nenhum material encontrado nos filhos. O objeto combinado pode ficar rosa/invisível.");
        }

        transform.rotation = oldRot;
        transform.position = oldPos;
        
        Debug.Log($"Malhas combinadas! {combine.Count} objetos foram unidos.");

#if UNITY_EDITOR
        // Salvar a mesh como asset para não perder (opcional, mas recomendado)
        // AssetDatabase.CreateAsset(myMeshFilter.mesh, "Assets/CombinedMesh.asset");
        // AssetDatabase.SaveAssets();
#endif
    }
}

#if UNITY_EDITOR
[CustomEditor(typeof(SimpleMeshCombiner))]
public class SimpleMeshCombinerEditor : Editor
{
    public override void OnInspectorGUI()
    {
        DrawDefaultInspector();

        SimpleMeshCombiner script = (SimpleMeshCombiner)target;
        if (GUILayout.Button("Combinar Malhas (Combine Meshes)"))
        {
            script.CombineMeshes();
        }
    }
}
#endif
