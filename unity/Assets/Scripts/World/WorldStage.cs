using UnityEngine;

namespace SweetOnline {
    /// <summary>程序化 3D 展示层。内置旋转体蛋形网格，不依赖外部模型资源。</summary>
    public class WorldStage : MonoBehaviour {
        public static WorldStage Instance { get; private set; }
        public Transform CharacterRoot { get; private set; }
        static readonly Color[] Colors = { new Color(1f,.55f,.68f), new Color(1f,.78f,.28f), new Color(.42f,.75f,1f), new Color(.55f,.9f,.7f) };
        int selected;
        float phase;

        public static WorldStage Ensure(Transform parent = null) {
            if (Instance != null) return Instance;
            var go = new GameObject("WorldStage");
            if (parent != null) go.transform.SetParent(parent, false);
            Instance = go.AddComponent<WorldStage>();
            return Instance;
        }
        void Awake() { if (Instance != null && Instance != this) { Destroy(gameObject); return; } Instance = this; BuildStage(); }
        void Update() {
            phase += Time.deltaTime * 3f;
            if (CharacterRoot == null) return;
            float wave = Mathf.Sin(phase);
            CharacterRoot.localPosition = new Vector3(0f, wave * .06f, 0f);
            CharacterRoot.localScale = new Vector3(1f + wave * .025f, 1f - wave * .025f, 1f + wave * .025f);
        }
        public void SelectColor(int index) {
            selected = Mathf.Abs(index) % Colors.Length;
            if (CharacterRoot == null) return;
            var body = CharacterRoot.Find("EggBody");
            if (body != null) { var renderer = body.GetComponent<Renderer>(); if (renderer != null) renderer.material.color = Colors[selected]; }
        }
        void BuildStage() {
            var root = new GameObject("CandyStage").transform;
            root.SetParent(transform, false);
            var floor = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            floor.name = "CandyPlatform"; floor.transform.SetParent(root, false);
            floor.transform.localPosition = new Vector3(0f, -0.95f, 0f);
            floor.transform.localScale = new Vector3(2.3f, .16f, 2.3f);
            var floorRenderer = floor.GetComponent<Renderer>();
            var floorMat = Mat(new Color(1f,.75f,.35f));
            if (floorRenderer != null && floorMat != null) floorRenderer.material = floorMat;
            CharacterRoot = BuildEgg(root);
        }
        Transform BuildEgg(Transform parent) {
            var root = new GameObject("EggCharacter").transform; root.SetParent(parent, false);
            var body = new GameObject("EggBody"); body.transform.SetParent(root, false); body.AddComponent<MeshFilter>().sharedMesh = EggMesh();
            var bodyRenderer = body.AddComponent<MeshRenderer>();
            var bodyMat = Mat(Colors[selected]);
            if (bodyMat != null) bodyRenderer.material = bodyMat;
            AddSphere(root, "EyeL", -.28f, .24f, -.57f, .12f, Color.white); AddSphere(root, "EyeR", .28f, .24f, -.57f, .12f, Color.white);
            AddSphere(root, "PupilL", -.28f, .24f, -.67f, .055f, new Color(.18f,.12f,.2f)); AddSphere(root, "PupilR", .28f, .24f, -.67f, .055f, new Color(.18f,.12f,.2f));
            AddSphere(root, "CheekL", -.48f, -.02f, -.54f, .11f, new Color(1f,.35f,.48f)); AddSphere(root, "CheekR", .48f, -.02f, -.54f, .11f, new Color(1f,.35f,.48f));
            AddSphere(root, "Bow", 0f, .78f, -.02f, .22f, new Color(1f,.25f,.5f));
            return root;
        }
        static Mesh EggMesh() {
            const int rings = 18, sides = 32; var vertices = new Vector3[(rings + 1) * sides]; var triangles = new int[rings * sides * 6];
            for (int y = 0; y <= rings; y++) { float t = y / (float)rings; float yy = -0.72f + t * 1.48f; float width = Mathf.Sin(t * Mathf.PI) * (.72f + .12f * t); for (int x = 0; x < sides; x++) { float a = x * Mathf.PI * 2f / sides; vertices[y * sides + x] = new Vector3(Mathf.Cos(a) * width, yy, Mathf.Sin(a) * width * .86f); } }
            int k = 0; for (int y = 0; y < rings; y++) for (int x = 0; x < sides; x++) { int n = (x + 1) % sides, a = y * sides + x, b = y * sides + n, c = (y + 1) * sides + x, d = (y + 1) * sides + n; triangles[k++] = a; triangles[k++] = c; triangles[k++] = b; triangles[k++] = b; triangles[k++] = c; triangles[k++] = d; }
            var mesh = new Mesh { name = "EggLatheMesh", vertices = vertices, triangles = triangles }; mesh.RecalculateNormals(); return mesh;
        }
        static void AddSphere(Transform parent, string name, float x, float y, float z, float scale, Color color) { var go = GameObject.CreatePrimitive(PrimitiveType.Sphere); go.name = name; go.transform.SetParent(parent, false); go.transform.localPosition = new Vector3(x,y,z); go.transform.localScale = Vector3.one * scale; var r = go.GetComponent<Renderer>(); var m = Mat(color); if (r != null && m != null) r.material = m; }
        static Material Mat(Color color) { return SweetMat.New(color, .55f); }
    }
}
