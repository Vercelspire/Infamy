using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class DiamondVisual : MonoBehaviour
{
    [Header("Diamond Settings")]
    [SerializeField] private float size = 1f;
    [SerializeField] private Color diamondColor = new Color(0f, 0.8f, 1f, 0.8f); // cyan with transparency
    [SerializeField] private Material diamondMaterial;

    void Start()
    {
        CreateDiamondShape();
    }

    void CreateDiamondShape()
    {
        // create top pyramid (crown of diamond)
        GameObject topPyramid = CreatePyramid("TopPyramid", size * 0.7f, false);
        topPyramid.transform.parent = transform;
        topPyramid.transform.localPosition = Vector3.up * (size * 0.3f);

        // create bottom pyramid (pavilion of diamond - inverted)
        GameObject bottomPyramid = CreatePyramid("BottomPyramid", size * 0.5f, true);
        bottomPyramid.transform.parent = transform;
        bottomPyramid.transform.localPosition = Vector3.down * (size * 0.1f);

        // apply shiny material to both pyramids
        ApplyMaterial(topPyramid);
        ApplyMaterial(bottomPyramid);
    }

    GameObject CreatePyramid(string name, float pyramidSize, bool inverted)
    {
        // create new gameobject for pyramid
        GameObject pyramid = new GameObject(name);
        MeshFilter meshFilter = pyramid.AddComponent<MeshFilter>();
        MeshRenderer meshRenderer = pyramid.AddComponent<MeshRenderer>();

        Mesh mesh = new Mesh();

        // define vertices and triangles based on orientation
        Vector3[] vertices;
        int[] triangles;

        if (!inverted)
        {
            // normal pyramid pointing up (crown)
            vertices = new Vector3[]
            {
                // base square vertices
                new Vector3(-pyramidSize, 0, -pyramidSize),
                new Vector3(pyramidSize, 0, -pyramidSize),
                new Vector3(pyramidSize, 0, pyramidSize),
                new Vector3(-pyramidSize, 0, pyramidSize),
                // apex point at top
                new Vector3(0, pyramidSize * 1.5f, 0)
            };

            // define triangle faces
            triangles = new int[]
            {
                // base triangles
                0, 2, 1,
                0, 3, 2,
                // side triangles
                0, 1, 4,
                1, 2, 4,
                2, 3, 4,
                3, 0, 4
            };
        }
        else
        {
            // inverted pyramid pointing down (pavilion)
            vertices = new Vector3[]
            {
                // base square vertices
                new Vector3(-pyramidSize, 0, -pyramidSize),
                new Vector3(pyramidSize, 0, -pyramidSize),
                new Vector3(pyramidSize, 0, pyramidSize),
                new Vector3(-pyramidSize, 0, pyramidSize),
                // apex point at bottom
                new Vector3(0, -pyramidSize * 1.2f, 0)
            };

            // define triangle faces (reversed winding for inverted)
            triangles = new int[]
            {
                // base triangles
                0, 1, 2,
                0, 2, 3,
                // side triangles
                0, 4, 1,
                1, 4, 2,
                2, 4, 3,
                3, 4, 0
            };
        }

        // assign vertices and triangles to mesh
        mesh.vertices = vertices;
        mesh.triangles = triangles;
        mesh.RecalculateNormals(); // calculate normals for lighting

        meshFilter.mesh = mesh;

        return pyramid;
    }

    void ApplyMaterial(GameObject obj)
    {
        MeshRenderer renderer = obj.GetComponent<MeshRenderer>();

        if (diamondMaterial != null)
        {
            // use custom material if assigned
            renderer.material = diamondMaterial;
        }
        else
        {
            // create default shiny material
            Material mat = new Material(Shader.Find("Standard"));
            mat.color = diamondColor;
            mat.SetFloat("_Metallic", 0.7f); // high metallic for shininess
            mat.SetFloat("_Glossiness", 0.9f); // high smoothness for reflection

            // set material to transparent rendering mode
            mat.SetFloat("_Mode", 3); // transparent mode
            mat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            mat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            mat.SetInt("_ZWrite", 0);
            mat.DisableKeyword("_ALPHATEST_ON");
            mat.EnableKeyword("_ALPHABLEND_ON");
            mat.DisableKeyword("_ALPHAPREMULTIPLY_ON");
            mat.renderQueue = 3000;

            renderer.material = mat;
        }
    }
}