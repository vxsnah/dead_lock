using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

// Sections are specified in metres about the grip. The optical axis is local +Z.
public sealed class FlashlightModel : MonoBehaviour
{
    internal const float LensZ = .166f;
    private readonly List<Mesh> meshes = new List<Mesh>();
    private readonly List<Material> finishes = new List<Material>();
    private Material glass;

    private struct Ring
    {
        public Vector3 center;
        public float width, height;
        public Ring(float x,float y,float z,float w,float h)
        { center = new Vector3(x,y,z); width = w; height = h; }
    }

    private Material Finish(string label, Color color, float metal, float smooth, string textureName = null)
    {
        var shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
        var mat = new Material(shader) { name = label, color = color };
        if (textureName != null)
        {
            var texture = Resources.Load<Texture2D>("PlayerFlashlight/" + textureName);
            if (texture != null)
            {
                mat.mainTexture = texture;
                mat.color = Color.white;
                mat.SetTexture("_EmissionMap", texture);
            }
        }
        mat.SetFloat("_Metallic", metal);
        mat.SetFloat("_Smoothness", smooth);
        mat.EnableKeyword("_EMISSION");
        mat.SetColor("_EmissionColor", color * .12f);
        finishes.Add(mat);
        return mat;
    }

    private void Surface(string label, Material material, int sides, Vector3 across, params Ring[] rings)
    {
        var vertices = new List<Vector3>();
        var triangles = new List<int>();
        var uv = new List<Vector2>();
        int row = sides + 1;
        float length = 0f, distance = 0f;
        for (int i = 1; i < rings.Length; i++)
            length += Vector3.Distance(rings[i-1].center, rings[i].center);

        Vector3 last = (rings[1].center - rings[0].center).normalized;
        for (int i = 0; i < rings.Length; i++)
        {
            if (i > 0) distance += Vector3.Distance(rings[i-1].center, rings[i].center);
            Vector3 tangent = (rings[Mathf.Min(i+1,rings.Length-1)].center-rings[Mathf.Max(0,i-1)].center).normalized;
            across = Vector3.ProjectOnPlane(Quaternion.FromToRotation(last,tangent)*across,tangent).normalized;
            Vector3 vertical = Vector3.Cross(tangent,across);
            for (int j = 0; j <= sides; j++)
            {
                float u = (float)j / sides;
                float angle = 2f * Mathf.PI * u;
                vertices.Add(rings[i].center + across*(rings[i].width*Mathf.Cos(angle))
                                             + vertical*(rings[i].height*Mathf.Sin(angle)));
                uv.Add(new Vector2(u, distance / Mathf.Max(.12f, length)));
                if (i == 0 || j == sides) continue;
                int a = (i-1)*row+j, b=a+1;
                triangles.AddRange(new[]{a,b,a+row,b,b+row,a+row});
            }
            last=tangent;
        }
        for (int cap = 0; cap < 2; cap++)
        {
            int source = cap * (rings.Length-1) * row;
            int first = vertices.Count;
            for (int j = 0; j < sides; j++)
            {
                float angle = 2f*Mathf.PI*j/sides;
                vertices.Add(vertices[source+j]);
                uv.Add(new Vector2(.5f+.48f*Mathf.Cos(angle), .5f+.48f*Mathf.Sin(angle)));
            }
            for (int j = 1; j < sides-1; j++)
                triangles.AddRange(cap == 0 ? new[]{first,first+j+1,first+j} : new[]{first,first+j,first+j+1});
        }
        var mesh = new Mesh {name=label};
        mesh.SetVertices(vertices);
        mesh.SetUVs(0,uv);
        mesh.SetTriangles(triangles,0);
        mesh.RecalculateNormals();
        var normals=mesh.normals;
        for (int i=0; i<rings.Length; i++)
        {
            int a=i*row, b=a+sides;
            normals[a]=normals[b]=(normals[a]+normals[b]).normalized;
        }
        mesh.normals=normals;
        mesh.RecalculateBounds();
        meshes.Add(mesh);
        var part=new GameObject(label,typeof(MeshFilter),typeof(MeshRenderer));
        part.layer=gameObject.layer;
        part.transform.SetParent(transform,false);
        part.GetComponent<MeshFilter>().sharedMesh=mesh;
        var renderer=part.GetComponent<MeshRenderer>();
        renderer.sharedMaterial=material;
        renderer.shadowCastingMode=ShadowCastingMode.Off;
    }

    private static Ring Barrel(float z,float r) => new Ring(0,0,z,r,r);

    internal void Build()
    {
        var metal=Finish("Anodized graphite",new Color(.22f,.24f,.25f),.48f,.44f,"WornAlloy");
        var rubber=Finish("Grip rubber",new Color(.11f,.12f,.12f),.03f,.25f,"GripRubber");
        var rim=Finish("Brushed aluminium",new Color(.51f,.54f,.53f),.8f,.70f);
        var glove=Finish("Brown leather",new Color(.32f,.22f,.16f),.02f,.34f,"GloveLeather");
        var fabric=Finish("Olive jacket",new Color(.22f,.24f,.18f),0f,.20f,"SleeveCanvas");
        glass=Finish("Lens",new Color(.58f,.67f,.68f),.38f,.9f);
        Surface("Housing",metal,48,Vector3.right,Barrel(-.113f,.022f),Barrel(-.109f,.027f),
            Barrel(-.095f,.028f),Barrel(-.090f,.024f),Barrel(.066f,.024f),Barrel(.076f,.030f),
            Barrel(.119f,.043f),Barrel(.153f,.044f),Barrel(.160f,.041f));
        for(int i=0;i<9;i++)
        {
            float z=-.083f+i*.016f;
            Surface("Grip ridge",rubber,36,Vector3.right,Barrel(z,.024f),Barrel(z+.002f,.0258f),
                Barrel(z+.005f,.0258f),Barrel(z+.007f,.024f));
        }
        Surface("Tail cap bevel",metal,40,Vector3.right,
            Barrel(-.120f,.019f),Barrel(-.118f,.025f),Barrel(-.114f,.028f),Barrel(-.108f,.028f));
        Surface("Recessed tail bumper",rubber,32,Vector3.right,
            Barrel(-.121f,.015f),Barrel(-.120f,.020f),Barrel(-.118f,.0205f));
        Surface("Switch surround",metal,24,Vector3.right,
            new Ring(0,.022f,.051f,.012f,.018f),new Ring(0,.026f,.051f,.011f,.017f));
        Surface("Rubber switch",rubber,20,Vector3.right,
            new Ring(0,.0262f,.051f,.009f,.014f),new Ring(0,.029f,.051f,.008f,.012f));
        Surface("Head collar",metal,40,Vector3.right,Barrel(.084f,.032f),Barrel(.086f,.034f),
            Barrel(.093f,.035f),Barrel(.095f,.034f));
        Surface("Front bezel",rim,48,Vector3.right,Barrel(.151f,.044f),Barrel(.156f,.045f),Barrel(.161f,.042f));
        Surface("Lens",glass,48,Vector3.right,Barrel(.1611f,.039f),Barrel(.163f,.037f),Barrel(.165f,.001f));
        Surface("Jacket sleeve",fabric,18,Vector3.right,
            new Ring(.246f,-.187f,-.39f,.066f,.063f),new Ring(.191f,-.148f,-.295f,.063f,.059f),
            new Ring(.131f,-.112f,-.207f,.049f,.052f),new Ring(.117f,-.099f,-.183f,.055f,.051f),
            new Ring(.105f,-.09f,-.164f,.044f,.042f),new Ring(.096f,-.080f,-.147f,.047f,.045f),
            new Ring(.082f,-.068f,-.121f,.037f,.034f));
        Surface("Folded jacket cuff",fabric,20,Vector3.right,
            new Ring(.103f,-.084f,-.158f,.044f,.042f),new Ring(.099f,-.081f,-.151f,.047f,.045f),
            new Ring(.085f,-.069f,-.126f,.043f,.039f),new Ring(.078f,-.063f,-.117f,.039f,.037f));
        Surface("Glove wrist and palm",glove,20,Vector3.right,
            new Ring(.095f,-.078f,-.148f,.032f,.034f),new Ring(.077f,-.061f,-.110f,.032f,.034f),
            new Ring(.047f,-.040f,-.069f,.029f,.038f),new Ring(.033f,-.018f,-.044f,.025f,.039f),
            new Ring(.031f,-.009f,-.002f,.023f,.038f),new Ring(.032f,-.008f,.026f,.018f,.030f),
            new Ring(.032f,-.009f,.039f,.009f,.019f));
        // Raised back panel tapers from the wrist into the four knuckles.
        Surface("Back of glove",glove,18,Vector3.up,
            new Ring(.061f,-.037f,-.084f,.018f,.006f),new Ring(.056f,-.028f,-.059f,.024f,.010f),
            new Ring(.054f,-.014f,-.030f,.029f,.009f),new Ring(.051f,-.009f,.007f,.028f,.008f),
            new Ring(.046f,-.009f,.027f,.018f,.004f));
        for(int i=0;i<4;i++)
        {
            float z=.029f-i*.0205f, r=.0109f-i*.0007f;
            float stagger = Mathf.Sin(i * 1.15f) * .004f;
            Surface("Knuckle "+(i+1),glove,14,Vector3.forward,
                new Ring(.034f,.003f,z,.009f,.008f),new Ring(.044f,-.004f,z,.010f,.012f),
                new Ring(.044f,-.014f,z+stagger,.009f,.011f),new Ring(.036f,-.023f,z+stagger,.008f,.007f));
            Surface("Finger "+(i+1),glove,14,Vector3.forward,
                new Ring(.040f,-.013f,z,r,r),new Ring(.030f,-.028f,z+.003f,r,r),
                new Ring(.007f,-.033f,z+.004f,r,r),new Ring(-.015f,-.027f,z+.004f,r,r),
                new Ring(-.027f,-.011f,z+.004f,r,r),new Ring(-.026f,.004f-i*.002f,z+.003f,r*.79f,r*.78f),
                new Ring(-.024f,.009f-i*.002f,z+.003f,r*.42f,r*.42f));
        }
        Surface("Thumb",glove,16,Vector3.forward,
            new Ring(.041f,0f,-.040f,.017f,.018f),new Ring(.035f,.020f,-.028f,.016f,.016f),
            new Ring(.024f,.031f,-.010f,.014f,.014f),new Ring(.005f,.034f,.009f,.012f,.012f),
            new Ring(-.009f,.028f,.023f,.011f,.010f),new Ring(-.014f,.024f,.029f,.006f,.006f));
    }

    internal void SetLit(bool lit) => glass.SetColor("_EmissionColor",lit ? new Color(1.1f,1.05f,.85f) : Color.black);

    private void OnDestroy()
    {
        foreach(var mesh in meshes) Destroy(mesh);
        foreach(var material in finishes) Destroy(material);
    }
}
