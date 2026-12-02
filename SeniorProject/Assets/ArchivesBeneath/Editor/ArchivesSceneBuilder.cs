// ArchivesSceneBuilder.cs  --  place in an "Editor" folder (e.g. Assets/ArchivesBeneath/Editor/)
//
// Menu: Archives Beneath > Build New Scene      (creates Assets/ArchivesBeneath/Scenes/ArchivesBeneath.unity)
//       Archives Beneath > Build Into Open Scene (adds the "ArchivesBeneath" root to the open scene)
//
// Generates, with NO external art: flat-shaded low-poly meshes, shared materials, ~50 reusable prefabs,
// and the full layered level (surface + Synthesis + corridors + 4 subject rooms + 4 dungeon layouts
// + Forgotten Archives + Custodians' Vault). Works with URP (Unity 6 default) or Built-in.
//
// World layout (units):  Level 0 at y=0   | Level -1 dungeons at (150+, -40, 0)
//                        Level -2 at y=-12 | Level -3 at y=-24 (reached by two physical stair flights)
// Conventions: pivots are bottom-centre, prefab "front" = local +Z, 1 unit = 1 metre,
//              opening width 5, standard ceiling 6, wall thickness 1.

#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using ArchivesBeneath.Layout;

namespace ArchivesBeneath.EditorTools
{
public static class ArchivesSceneBuilder
{
    // ---------------------------------------------------------------- constants
    const string Root = "Assets/ArchivesBeneath";
    const float W = 5f;           // corridor / opening width
    const float H = 6f;           // standard ceiling height
    const float HUB_A = 10f;      // Synthesis apothem  (=> ~21.6 across)
    const float HUB_H = 8f;
    const float ROOM = 14f;       // subject room interior
    const float ROOM_H = 7f;
    const float SEG = 5f;         // corridor module length
    const int CORR_SEGS = 3;
    const float HALL = 6f;        // gap between dungeon chambers

    static readonly Dictionary<string, Material> M = new Dictionary<string, Material>();
    static readonly Dictionary<string, Mesh> Meshes = new Dictionary<string, Mesh>();
    static readonly Dictionary<string, GameObject> P = new Dictionary<string, GameObject>();
    static readonly List<LayoutRoom> Rooms = new List<LayoutRoom>();
    static readonly List<LayoutConnection> Conns = new List<LayoutConnection>();
    static readonly Dictionary<int, GameObject> lastDoors = new Dictionary<int, GameObject>();
    static readonly Dictionary<int, GameObject> hubDoors = new Dictionary<int, GameObject>();
    static readonly SubjectArea[] Subs = { SubjectArea.Mathematics, SubjectArea.Science, SubjectArea.History, SubjectArea.English };
    static readonly string[] SubId = { "MATH", "SCI", "HIST", "ENG" };
    static readonly string[] SubTitle = { "Hall of Measures", "Hall of Inquiry", "Hall of Records", "Hall of Language" };
    static Transform sceneRoot, connRoot;
    static LayoutRoom hubRoom;
    static readonly Dictionary<string, LayoutRoom> subjectRooms = new Dictionary<string, LayoutRoom>();

    // ---------------------------------------------------------------- menu
    [MenuItem("Archives Beneath/Build New Scene")]
    public static void BuildNewScene()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        var sc = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        BuildAll();
        EditorSceneManager.SaveScene(sc, Root + "/Scenes/ArchivesBeneath.unity");
        Debug.Log("[Archives] Scene saved to " + Root + "/Scenes/ArchivesBeneath.unity");
    }

    [MenuItem("Archives Beneath/Build Into Open Scene")]
    public static void BuildIntoOpenScene()
    {
        var old = GameObject.Find("ArchivesBeneath");
        if (old != null) Object.DestroyImmediate(old);
        BuildAll();
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
    }

    // ---------------------------------------------------------------- orchestration
    static void BuildAll()
    {
        M.Clear(); Meshes.Clear(); P.Clear(); Rooms.Clear(); Conns.Clear(); hubDoors.Clear(); subjectRooms.Clear();
        EnsureFolders();
        MakeMeshes();
        MakeMaterials();
        MakePrefabs();

        sceneRoot = new GameObject("ArchivesBeneath").transform;
        var l0 = Empty(sceneRoot, "Level0_Surface_Synthesis", Vector3.zero, 0);
        connRoot = Empty(sceneRoot, "Connections", Vector3.zero, 0);

        BuildHub(l0);                                   // 1 Synthesis
        BuildCorridors(l0);                             // 2 corridors
        BuildSubjectRooms(l0);                          // 3+4 subject rooms + dungeon entrance points
        BuildSurface(l0);                               // surface entrance
        BuildDungeons(Empty(sceneRoot, "LevelMinus1_Dungeons", Vector3.zero, 0));          // 5
        BuildForgotten(Empty(sceneRoot, "LevelMinus2_ForgottenArchives", Vector3.zero, 0)); // 6
        BuildVault(Empty(sceneRoot, "LevelMinus3_CustodiansVault", Vector3.zero, 0));       // 7
        BuildLighting();                                // 8
        MarkStatic(sceneRoot);
        SpawnTestPlayer();
        WriteSceneMap();
        AssetDatabase.SaveAssets();
        Debug.Log("[Archives] Build complete: " + Rooms.Count + " rooms, " + Conns.Count + " connections, " + P.Count + " prefabs.");
    }

    static void EnsureFolders()
    {
        foreach (var f in new[] { "Materials", "Meshes", "Prefabs", "Prefabs/Dungeons", "Scenes", "Scripts", "Editor" })
            Directory.CreateDirectory(Root + "/" + f);
        AssetDatabase.Refresh();
    }

    // ---------------------------------------------------------------- small helpers
    static Vector3 V(float x, float y, float z) { return new Vector3(x, y, z); }
    static Vector3 Y(float yaw) { return new Vector3(0, yaw, 0); }
    static Vector3 Dir(float deg) { float r = deg * Mathf.Deg2Rad; return new Vector3(Mathf.Sin(r), 0, Mathf.Cos(r)); }   // 0=+Z(N) 90=+X(E)
    static Color HexC(string h) { Color c; ColorUtility.TryParseHtmlString(h, out c); return c; }
    static string GlowKey(SubjectArea s) { return s == SubjectArea.None ? "glowNeutral" : "glow" + s; }
    static string BannerKey(SubjectArea s) { return "banner" + s; }
    static Color SubjColor(SubjectArea s)
    {
        switch (s)
        {
            case SubjectArea.Mathematics: return HexC("#4f8cff");
            case SubjectArea.Science: return HexC("#3ed17a");
            case SubjectArea.History: return HexC("#e5533d");
            case SubjectArea.English: return HexC("#b06cff");
            default: return HexC("#e0b84a");
        }
    }

    static Transform Empty(Transform p, string name, Vector3 pos, float yaw)
    {
        var g = new GameObject(name);
        g.transform.SetParent(p, false);
        g.transform.localPosition = pos;
        g.transform.localRotation = Quaternion.Euler(0, yaw, 0);
        return g.transform;
    }

    /// <summary>One flat-shaded mesh piece. Box pieces have a bottom-centre pivot and unit size.</summary>
    static GameObject Piece(Transform parent, string name, string mesh, string mat, Vector3 pos, Vector3 scale, Vector3 euler = default(Vector3), bool col = true)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        go.transform.localRotation = Quaternion.Euler(euler);
        go.transform.localScale = scale;
        go.AddComponent<MeshFilter>().sharedMesh = Meshes[mesh];
        go.AddComponent<MeshRenderer>().sharedMaterial = M[mat];
        if (col)
        {
            if (mesh == "Box") { var b = go.AddComponent<BoxCollider>(); b.center = V(0, 0.5f, 0); b.size = Vector3.one; }
            else { var mc = go.AddComponent<MeshCollider>(); mc.sharedMesh = Meshes[mesh]; mc.convex = true; }
        }
        return go;
    }

    static GameObject Inst(string prefab, Transform parent, Vector3 pos, float yaw = 0f, Vector3? scale = null)
    {
        var go = (GameObject)PrefabUtility.InstantiatePrefab(P[prefab], parent);
        go.transform.localPosition = pos;
        go.transform.localRotation = Quaternion.Euler(0, yaw, 0);
        if (scale.HasValue) go.transform.localScale = scale.Value;
        return go;
    }

    static GameObject Prefab(string name, System.Action<Transform> build)
    {
        var root = new GameObject(name);
        build(root.transform);
        var prefab = PrefabUtility.SaveAsPrefabAsset(root, Root + "/Prefabs/" + name + ".prefab");
        Object.DestroyImmediate(root);
        P[name] = prefab;
        return prefab;
    }

    static Light Lamp(Transform p, Vector3 pos, Color c, float intensity, float range)
    {
        var go = new GameObject("Light");
        go.transform.SetParent(p, false);
        go.transform.localPosition = pos;
        var l = go.AddComponent<Light>();
        l.type = LightType.Point; l.color = c; l.intensity = intensity; l.range = range; l.shadows = LightShadows.None;
        return l;
    }

    static void SetMat(GameObject go, string namePrefix, string mat)
    {
        foreach (var r in go.GetComponentsInChildren<Renderer>(true))
            if (r.name.StartsWith(namePrefix)) r.sharedMaterial = M[mat];
    }

    static LayoutRoom MakeRoom(Transform t, string id, string title, RoomKind k, SubjectArea s, int level, Vector3 size, Vector3 center)
    {
        var r = t.gameObject.AddComponent<LayoutRoom>();
        r.roomId = id; r.displayName = title; r.kind = k; r.subject = s; r.level = level; r.size = size; r.localCenter = center;
        Rooms.Add(r);
        return r;
    }

    static LayoutSpawn Spawn(Transform p, string name, Vector3 pos, float yaw, SpawnKind k, int hotkey = 0)
    {
        var s = Empty(p, name, pos, yaw).gameObject.AddComponent<LayoutSpawn>();
        s.kind = k; s.debugHotkey = hotkey; return s;
    }

    static LayoutInteraction Interact(Transform p, string name, Vector3 pos, InteractionKind k, SubjectArea s = SubjectArea.None)
    {
        var i = Empty(p, name, pos, 0).gameObject.AddComponent<LayoutInteraction>();
        i.kind = k; i.subject = s; return i;
    }

    static ConnectionKind KindOf(string prefab)
    {
        switch (prefab)
        {
            case "Door_KeyLocked": return ConnectionKind.KeyDoor;
            case "Door_Knowledge": return ConnectionKind.KnowledgeDoor;
            case "Door_KeyAndKnowledge": return ConnectionKind.KeyAndKnowledgeDoor;
            case "Door_SealedStair": return ConnectionKind.SealedStairwell;
            default: return ConnectionKind.OpenArch;
        }
    }

    static LayoutConnection Connect(Transform parent, string id, LayoutRoom a, LayoutRoom b, ConnectionKind kind, Vector3 worldPos, Vector3 worldAxisAtoB, SubjectArea subj = SubjectArea.None, LayoutDoorMount mount = null)
    {
        var go = new GameObject("Connection_" + id);
        go.transform.SetParent(parent, false);
        go.transform.position = worldPos;
        if (worldAxisAtoB.sqrMagnitude > 0.001f) go.transform.rotation = Quaternion.LookRotation(worldAxisAtoB);
        var c = go.AddComponent<LayoutConnection>();
        c.connectionId = id; c.kind = kind; c.subject = subj; c.roomA = a; c.roomB = b; c.doorMount = mount;
        var pa = new GameObject("PointA").transform; pa.SetParent(go.transform, false); pa.localPosition = V(0, 0.1f, -2f);
        var pb = new GameObject("PointB").transform; pb.SetParent(go.transform, false); pb.localPosition = V(0, 0.1f, 2f);
        c.pointA = pa; c.pointB = pb;
        if (a != null) a.connections.Add(c);
        if (b != null) b.connections.Add(c);
        Conns.Add(c);
        return c;
    }

    static void TintDoor(GameObject door, SubjectArea s)
    {
        if (door == null) return;
        var mount = door.GetComponent<LayoutDoorMount>();
        mount.subject = s;
        SetMat(door, "SubjectGlow", GlowKey(s));
        if (mount.symbolSlot != null && s != SubjectArea.None)
            Inst("Carving_" + s, mount.symbolSlot, Vector3.zero, 0, V(0.8f, 0.8f, 0.8f));
    }

    static LayoutDoorMount MountOf(GameObject door) { return door != null ? door.GetComponent<LayoutDoorMount>() : null; }

    // ================================================================= MESHES (flat shaded)
    class MB
    {
        public List<Vector3> v = new List<Vector3>(), n = new List<Vector3>();
        public List<int> t = new List<int>();

        // Adds an UNSHARED triangle (=> flat shading) and orients it toward 'outward'.
        public void Tri(Vector3 a, Vector3 b, Vector3 c, Vector3 outward)
        {
            var nn = Vector3.Cross(b - a, c - a);
            if (Vector3.Dot(nn, outward) < 0) { var tmp = b; b = c; c = tmp; nn = -nn; }
            nn.Normalize();
            int i = v.Count;
            v.Add(a); v.Add(b); v.Add(c); n.Add(nn); n.Add(nn); n.Add(nn);
            t.Add(i); t.Add(i + 1); t.Add(i + 2);
        }
        public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 outward) { Tri(a, b, c, outward); Tri(a, c, d, outward); }

        public void BoxUnit()
        {
            float h = 0.5f;
            var p000 = V3(-h, 0, -h); var p100 = V3(h, 0, -h); var p110 = V3(h, 1, -h); var p010 = V3(-h, 1, -h);
            var p001 = V3(-h, 0, h); var p101 = V3(h, 0, h); var p111 = V3(h, 1, h); var p011 = V3(-h, 1, h);
            Quad(p000, p100, p110, p010, Vector3.back);
            Quad(p101, p001, p011, p111, Vector3.forward);
            Quad(p001, p000, p010, p011, Vector3.left);
            Quad(p100, p101, p111, p110, Vector3.right);
            Quad(p010, p110, p111, p011, Vector3.up);
            Quad(p000, p001, p101, p100, Vector3.down);
        }

        // Prism / frustum / cone / pyramid, axis = Y, pivot at base centre.
        public void Frustum(int sides, float r0, float r1, float y0, float y1, float rotDeg)
        {
            for (int i = 0; i < sides; i++)
            {
                float a0 = i / (float)sides * Mathf.PI * 2f + rotDeg * Mathf.Deg2Rad;
                float a1 = (i + 1) / (float)sides * Mathf.PI * 2f + rotDeg * Mathf.Deg2Rad;
                var b0 = V3(Mathf.Sin(a0) * r0, y0, Mathf.Cos(a0) * r0);
                var b1 = V3(Mathf.Sin(a1) * r0, y0, Mathf.Cos(a1) * r0);
                var t0 = V3(Mathf.Sin(a0) * r1, y1, Mathf.Cos(a0) * r1);
                var t1 = V3(Mathf.Sin(a1) * r1, y1, Mathf.Cos(a1) * r1);
                float am = (a0 + a1) * 0.5f;
                var outward = V3(Mathf.Sin(am), 0, Mathf.Cos(am));
                if (r0 > 0.0001f && r1 > 0.0001f) Quad(b0, b1, t1, t0, outward);
                else if (r1 <= 0.0001f) Tri(b0, b1, t0, outward);
                else Tri(b0, t1, t0, outward);
                if (r0 > 0.0001f) Tri(V3(0, y0, 0), b0, b1, Vector3.down);
                if (r1 > 0.0001f) Tri(V3(0, y1, 0), t0, t1, Vector3.up);
            }
        }

        public void Ico()
        {
            float k = (1f + Mathf.Sqrt(5f)) / 2f;
            var p = new[] { V3(-1, k, 0), V3(1, k, 0), V3(-1, -k, 0), V3(1, -k, 0), V3(0, -1, k), V3(0, 1, k),
                            V3(0, -1, -k), V3(0, 1, -k), V3(k, 0, -1), V3(k, 0, 1), V3(-k, 0, -1), V3(-k, 0, 1) };
            for (int i = 0; i < p.Length; i++) p[i] = p[i].normalized * 0.5f;
            int[] f = { 0,11,5, 0,5,1, 0,1,7, 0,7,10, 0,10,11, 1,5,9, 5,11,4, 11,10,2, 10,7,6, 7,1,8,
                        3,9,4, 3,4,2, 3,2,6, 3,6,8, 3,8,9, 4,9,5, 2,4,11, 6,2,10, 8,6,7, 9,8,1 };
            for (int i = 0; i < f.Length; i += 3) { var a = p[f[i]]; var b = p[f[i + 1]]; var c = p[f[i + 2]]; Tri(a, b, c, a + b + c); }
        }

        static Vector3 V3(float x, float y, float z) { return new Vector3(x, y, z); }
    }

    static void SaveMesh(string name, System.Action<MB> build)
    {
        var mb = new MB(); build(mb);
        string path = Root + "/Meshes/AB_" + name + ".asset";
        var m = AssetDatabase.LoadAssetAtPath<Mesh>(path);
        bool isNew = m == null;
        if (isNew) m = new Mesh();
        m.Clear(); m.name = "AB_" + name;
        m.SetVertices(mb.v); m.SetNormals(mb.n); m.SetTriangles(mb.t, 0);
        m.RecalculateBounds();
        if (isNew) AssetDatabase.CreateAsset(m, path); else EditorUtility.SetDirty(m);
        Meshes[name] = m;
    }

    static void MakeMeshes()
    {
        SaveMesh("Box", mb => mb.BoxUnit());
        SaveMesh("Oct", mb => mb.Frustum(8, 0.5f, 0.5f, 0, 1, 22.5f));       // octagonal prism, also used as "cylinder"
        SaveMesh("TaperUp", mb => mb.Frustum(8, 0.35f, 0.5f, 0, 1, 22.5f));  // capital / goblet
        SaveMesh("Hex", mb => mb.Frustum(6, 0.5f, 0.5f, 0, 1, 0));
        SaveMesh("Cone", mb => mb.Frustum(8, 0.5f, 0f, 0, 1, 22.5f));
        SaveMesh("Pyr", mb => mb.Frustum(4, 0.5f, 0f, 0, 1, 45f));
        SaveMesh("Ico", mb => mb.Ico());                                      // centre pivot
        SaveMesh("Crystal", mb =>
        {
            mb.Frustum(6, 0.25f, 0.5f, 0f, 0.2f, 0);
            mb.Frustum(6, 0.5f, 0.5f, 0.2f, 0.65f, 0);
            mb.Frustum(6, 0.5f, 0f, 0.65f, 1f, 0);
        });
    }

    // ================================================================= MATERIALS (shared, flat colours)
    static void Mat(string name, string hex, float emis = 0f)
    {
        string path = Root + "/Materials/AB_" + name + ".mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null)
        {
            var sh = Shader.Find("Universal Render Pipeline/Lit");
            if (sh == null) sh = Shader.Find("Standard");
            m = new Material(sh);
            AssetDatabase.CreateAsset(m, path);
        }
        Color c = HexC(hex);
        if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", c);
        if (m.HasProperty("_Color")) m.SetColor("_Color", c);
        if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", 0.08f);
        if (m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness", 0.08f);
        if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", 0f);
        if (emis > 0f)
        {
            m.EnableKeyword("_EMISSION");
            m.SetColor("_EmissionColor", c * emis);
            m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
        }
        EditorUtility.SetDirty(m);
        M[name] = m;
    }

    static void MakeMaterials()
    {
        Mat("stone", "#7b7f8a"); Mat("stoneDark", "#555966"); Mat("stoneLight", "#9fa3ad");
        Mat("floor", "#4a4e59"); Mat("floorLight", "#5d626e");
        Mat("wood", "#7a5232"); Mat("woodDark", "#573a22"); Mat("iron", "#393d46");
        Mat("moss", "#5b8a3c"); Mat("mossDark", "#3f6a2c"); Mat("root", "#6a4a2e");
        Mat("parchment", "#d8c9a0"); Mat("gold", "#cfa23a"); Mat("pit", "#15171d");
        Mat("rock", "#6f7478"); Mat("grass", "#4d7a3a"); Mat("foliage", "#3f7d3a");
        Mat("bookRed", "#8a3b3b"); Mat("bookBlue", "#3b5a8a"); Mat("bookGreen", "#3b7a4f");
        Mat("unstable", "#b8864b"); Mat("hazard", "#c0392b", 0.8f);
        Mat("crystal", "#5ee6ff", 1.6f);
        Mat("glowNeutral", "#e0b84a", 0.9f);
        Mat("glowMathematics", "#4f8cff", 1.1f); Mat("glowScience", "#3ed17a", 1.1f);
        Mat("glowHistory", "#e5533d", 1.1f); Mat("glowEnglish", "#b06cff", 1.1f);
        Mat("bannerMathematics", "#2f5fbf", 0.15f); Mat("bannerScience", "#25a05a", 0.15f);
        Mat("bannerHistory", "#b8402e", 0.15f); Mat("bannerEnglish", "#8a4fd0", 0.15f); Mat("bannerNone", "#8a6a2a", 0.1f);
        Mat("lockRed", "#ff3b30", 1.6f); Mat("lockGreen", "#34c759", 1.6f);
    }

    // ================================================================= PREFABS (the modular kit)
    static void MakePrefabs()
    {
        Prefab("Pillar", t =>
        {
            Piece(t, "Plinth", "Oct", "stoneDark", V(0, 0, 0), V(1.8f, 0.4f, 1.8f));
            Piece(t, "Shaft", "Oct", "stone", V(0, 0.4f, 0), V(1.2f, 4.8f, 1.2f));
            Piece(t, "Band", "Oct", "stoneLight", V(0, 2.4f, 0), V(1.32f, 0.18f, 1.32f), col: false);
            Piece(t, "Capital", "TaperUp", "stoneLight", V(0, 5.2f, 0), V(1.9f, 0.4f, 1.9f));
            Piece(t, "Abacus", "Box", "stoneDark", V(0, 5.6f, 0), V(1.9f, 0.4f, 1.9f));
        });

        Prefab("Wall_Unit", t =>   // 1 long x 6 tall x 1 thick; scale X to lengthen
        {
            Piece(t, "Wall", "Box", "stone", V(0, 0, 0), V(1, H, 1));
            Piece(t, "Skirting", "Box", "stoneDark", V(0, 0, 0), V(1, 0.5f, 1.15f), col: false);
            Piece(t, "CourseLow", "Box", "stoneLight", V(0, 2f, 0), V(1, 0.12f, 1.04f), col: false);
            Piece(t, "CourseHigh", "Box", "stoneLight", V(0, 4f, 0), V(1, 0.12f, 1.04f), col: false);
            Piece(t, "Cornice", "Box", "stoneDark", V(0, 5.55f, 0), V(1, 0.45f, 1.2f), col: false);
        });

        Prefab("Archway", t =>     // 6.6 outer, 5.0 clear opening, 6.0 tall, 1.0 deep
        {
            foreach (int sx in new[] { -1, 1 })
            {
                Piece(t, "Pier", "Box", "stoneLight", V(sx * 2.9f, 0, 0), V(0.8f, 5.2f, 1f));
                Piece(t, "Corbel", "Box", "stone", V(sx * 2.25f, 4.7f, 0), V(0.5f, 0.5f, 1f));
            }
            Piece(t, "Lintel", "Box", "stone", V(0, 5.2f, 0), V(6.6f, 0.8f, 1f));
            Piece(t, "Keystone", "Box", "stoneLight", V(0, 4.75f, 0), V(0.9f, 0.5f, 1.1f), col: false);
        });

        Prefab("FloorTile_5x5", t =>
        {
            Piece(t, "Base", "Box", "floor", V(0, -0.5f, 0), V(5, 0.5f, 5));
            Piece(t, "Inset", "Box", "floorLight", V(0, -0.05f, 0), V(4.4f, 0.07f, 4.4f), col: false);
        });

        Prefab("StairModule", t => // 6 steps, rise 0.5 run 1.0, ascends toward +Z, 5 wide
        {
            Piece(t, "Under", "Box", "stoneDark", V(0, -3f, 3f), V(5, 3f, 6));
            for (int i = 0; i < 6; i++)
                Piece(t, "Step" + i, "Box", i % 2 == 0 ? "stone" : "stoneLight", V(0, 0, i + 0.5f), V(5, 0.5f * (i + 1), 1));
        });

        foreach (var s in Subs) CarvingPrefab(s);

        Prefab("Pedestal", t =>
        {
            Piece(t, "Plinth", "Oct", "stoneDark", V(0, 0, 0), V(1.2f, 0.25f, 1.2f));
            Piece(t, "Shaft", "Oct", "stone", V(0, 0.25f, 0), V(0.8f, 0.75f, 0.8f));
            Piece(t, "Top", "Box", "stoneLight", V(0, 1.0f, 0), V(1.0f, 0.15f, 1.0f));
        });

        Prefab("StoneTablet", t =>
        {
            Piece(t, "Base", "Box", "stoneDark", V(0, 0, 0), V(1.3f, 0.3f, 0.6f));
            Piece(t, "Slab", "Box", "stone", V(0, 0.3f, 0), V(1f, 1.8f, 0.25f));
            for (int i = 0; i < 5; i++)
                Piece(t, "Line" + i, "Box", "stoneDark", V(0, 0.55f + i * 0.28f, 0.13f), V(0.7f - (i % 2) * 0.15f, 0.06f, 0.03f), col: false);
        });

        Prefab("Bookshelf", t => BookshelfBuild(t, false));
        Prefab("BookshelfDamaged", t => BookshelfBuild(t, true));

        Prefab("Desk", t =>
        {
            Piece(t, "Top", "Box", "wood", V(0, 0.9f, 0), V(2.6f, 0.15f, 1.2f));
            Piece(t, "LegL", "Box", "woodDark", V(-1.15f, 0, 0), V(0.2f, 0.9f, 1.0f));
            Piece(t, "LegR", "Box", "woodDark", V(1.15f, 0, 0), V(0.2f, 0.9f, 1.0f));
            Piece(t, "Book", "Box", "bookRed", V(-0.5f, 1.05f, 0), V(0.5f, 0.08f, 0.35f), Y(15), false);
            Piece(t, "Scroll", "Oct", "parchment", V(0.5f, 1.12f, 0.1f), V(0.12f, 0.6f, 0.12f), V(0, 20, 90), false);
        });

        Prefab("CrystalLamp", t =>
        {
            Piece(t, "Bracket", "Box", "iron", V(0, 0, 0), V(0.12f, 0.5f, 0.12f), col: false);
            Piece(t, "Crystal", "Crystal", "crystal", V(0, 0.45f, 0), V(0.3f, 0.55f, 0.3f), col: false);
            Lamp(t, V(0, 0.8f, 0.15f), HexC("#8fe8ff"), 1.5f, 9f);
        });

        Prefab("CrystalCluster", t =>
        {
            Piece(t, "Rock", "Box", "stoneDark", V(0, 0, 0), V(0.9f, 0.15f, 0.9f), col: false);
            Piece(t, "C1", "Crystal", "crystal", V(0, 0.1f, 0), V(0.5f, 1.2f, 0.5f), col: false);
            Piece(t, "C2", "Crystal", "crystal", V(0.35f, 0.1f, 0.2f), V(0.35f, 0.8f, 0.35f), V(0, 30, 12), false);
            Piece(t, "C3", "Crystal", "crystal", V(-0.3f, 0.1f, 0.1f), V(0.3f, 0.6f, 0.3f), V(0, -20, -14), false);
        });

        Prefab("Banner", t =>
        {
            Piece(t, "Pole", "Box", "iron", V(0, 2.9f, 0.05f), V(1.3f, 0.08f, 0.08f), col: false);
            Piece(t, "Cloth", "Box", "bannerNone", V(0, 0.3f, 0.05f), V(1f, 2.6f, 0.05f), col: false);
            Piece(t, "Emblem", "Box", "gold", V(0, 1.5f, 0.09f), V(0.4f, 0.4f, 0.03f), col: false);
        });

        Prefab("Statue", t =>
        {
            Piece(t, "Base", "Box", "stoneDark", V(0, 0, 0), V(1.2f, 0.3f, 1.2f));
            Piece(t, "Legs", "Box", "stone", V(0, 0.3f, 0), V(0.5f, 0.9f, 0.4f));
            Piece(t, "Torso", "Box", "stone", V(0, 1.2f, 0), V(0.7f, 0.8f, 0.45f));
            Piece(t, "Shoulders", "Box", "stoneLight", V(0, 1.9f, 0), V(1.0f, 0.25f, 0.45f));
            Piece(t, "Head", "Ico", "stoneLight", V(0, 2.45f, 0), V(0.4f, 0.4f, 0.4f), col: false);
            Piece(t, "Tome", "Box", "gold", V(0.45f, 1.3f, 0.25f), V(0.3f, 0.35f, 0.08f), V(0, 0, -10), false);
        });

        Prefab("Scrolls", t =>
        {
            for (int i = 0; i < 4; i++)
                Piece(t, "Scroll" + i, "Oct", "parchment", V(0.3f, 0.07f + (i == 3 ? 0.14f : 0), -0.2f + i * 0.14f), V(0.12f, 0.8f, 0.12f), V(0, 12 * i, 90), false);
        });

        Prefab("FallenPillar", t =>
        {
            Piece(t, "Stub", "Oct", "stoneDark", V(3.0f, 0, 0), V(1.8f, 0.6f, 1.8f));
            Piece(t, "Shaft", "Oct", "stone", V(1.6f, 0.6f, 0), V(1.2f, 3.2f, 1.2f), V(0, 0, 90));
            Piece(t, "Chunk", "Oct", "stone", V(-2.2f, 0.5f, 0.8f), V(1.1f, 0.8f, 1.1f), V(0, 0, 70));
            Piece(t, "Rubble1", "Box", "stoneDark", V(-0.5f, 0, 0.9f), V(0.5f, 0.3f, 0.4f), Y(20), false);
            Piece(t, "Rubble2", "Box", "stoneDark", V(0.9f, 0, -0.8f), V(0.4f, 0.25f, 0.5f), Y(-35), false);
        });

        Prefab("TabletBroken", t =>
        {
            Piece(t, "Left", "Box", "stone", V(-0.3f, 0, 0), V(0.6f, 1.5f, 0.22f), V(0, 0, 3));
            Piece(t, "Right", "Box", "stoneDark", V(0.45f, 0, 0.2f), V(0.7f, 0.5f, 0.22f), V(0, 15, -70));
            Piece(t, "Line1", "Box", "stoneDark", V(-0.3f, 1.0f, 0.12f), V(0.4f, 0.05f, 0.03f), col: false);
            Piece(t, "Line2", "Box", "stoneDark", V(-0.3f, 0.7f, 0.12f), V(0.3f, 0.05f, 0.03f), col: false);
        });

        Prefab("MossPatch", t =>
        {
            Piece(t, "M1", "Ico", "moss", V(0, 0.06f, 0), V(1.2f, 0.25f, 0.9f), Y(10), false);
            Piece(t, "M2", "Ico", "mossDark", V(0.6f, 0.05f, 0.4f), V(0.7f, 0.2f, 0.6f), Y(50), false);
            Piece(t, "M3", "Ico", "moss", V(-0.5f, 0.05f, -0.3f), V(0.6f, 0.2f, 0.5f), Y(-30), false);
        });

        Prefab("HangingRoots", t =>   // origin at the ceiling attachment; hangs down
        {
            float[] len = { 1.8f, 2.4f, 1.3f, 2.0f, 1.0f };
            for (int i = 0; i < len.Length; i++)
                Piece(t, "Root" + i, "Oct", "root", V(-0.4f + i * 0.2f, -len[i], (i % 2) * 0.15f), V(0.09f, len[i], 0.09f), V((i - 2) * 4, 0, (i - 2) * 3), false);
        });

        Prefab("Plants", t =>
        {
            for (int i = 0; i < 5; i++)
                Piece(t, "Leaf" + i, "Cone", i % 2 == 0 ? "moss" : "mossDark", V(Mathf.Sin(i * 1.26f) * 0.15f, 0, Mathf.Cos(i * 1.26f) * 0.15f),
                      V(0.25f, 0.9f - i * 0.08f, 0.15f), V(Mathf.Cos(i * 1.26f) * 20, i * 72, Mathf.Sin(i * 1.26f) * 20), false);
            Piece(t, "Stalk", "Oct", "parchment", V(0.45f, 0, 0.2f), V(0.07f, 0.3f, 0.07f), col: false);
            Piece(t, "Cap", "Cone", "glowEnglish", V(0.45f, 0.3f, 0.2f), V(0.28f, 0.14f, 0.28f), col: false);
        });

        Prefab("MagicOrb", t =>
        {
            var orb = Piece(t, "Orb", "Ico", "glowNeutral", V(0, 1.6f, 0), V(0.35f, 0.35f, 0.35f), col: false);
            orb.AddComponent<LayoutSpinner>();
            Lamp(t, V(0, 1.6f, 0), HexC("#ffd27a"), 1.3f, 8f);
        });

        Prefab("StoryProp", t =>   // abandoned camp: bedroll, satchel, candle
        {
            Piece(t, "Bedroll", "Box", "woodDark", V(0, 0, 0), V(1.4f, 0.12f, 0.6f), Y(8), false);
            Piece(t, "Satchel", "Box", "wood", V(0.9f, 0, 0.1f), V(0.4f, 0.3f, 0.25f), Y(-20), false);
            Piece(t, "Candle", "Oct", "parchment", V(-0.8f, 0, 0.3f), V(0.1f, 0.25f, 0.1f), col: false);
            Piece(t, "Flame", "Ico", "glowNeutral", V(-0.8f, 0.3f, 0.3f), V(0.08f, 0.08f, 0.08f), col: false);
        });

        Prefab("DungeonPortal", t =>
        {
            Piece(t, "PierL", "Box", "stoneLight", V(-1.75f, 0, 0), V(0.5f, 3.8f, 0.9f));
            Piece(t, "PierR", "Box", "stoneLight", V(1.75f, 0, 0), V(0.5f, 3.8f, 0.9f));
            Piece(t, "Lintel", "Box", "stone", V(0, 3.8f, 0), V(4.0f, 0.5f, 0.9f));
            Piece(t, "SubjectGlowPortal", "Box", "glowNeutral", V(0, 0, 0.05f), V(3.0f, 3.8f, 0.1f), col: false);
            Piece(t, "SubjectGlowPlaque", "Box", "glowNeutral", V(0, 4.35f, 0.1f), V(1.2f, 0.45f, 0.08f), col: false);
            Piece(t, "FloorRing", "Oct", "stoneLight", V(0, 0, 1.0f), V(3.6f, 0.06f, 3.6f), col: false);
            Empty(t, "InteractionPrompt", V(0, 1.4f, 1.6f), 0);
            Empty(t, "EntryPoint", V(0, 0, 1.9f), 0);
        });

        Prefab("Corridor_Pillared", t =>
        {
            CorridorShell(t, false);
            foreach (int sx in new[] { -1, 1 }) Inst("Pillar", t, V(sx * 2.6f, 0, 0), 0, V(0.6f, 1f, 0.6f));
            Inst("CrystalLamp", t, V(-2.0f, 3.2f, 0), 90);
        });
        Prefab("Corridor_Alcove", t =>
        {
            CorridorShell(t, true);
            foreach (int sx in new[] { -1, 1 }) Inst("CrystalLamp", t, V(sx * 2.75f, 1.0f, 0), -sx * 90);
        });

        // progression doors (all share the same 5-wide opening)
        DoorPrefab("Door_OpenArch", ConnectionKind.OpenArch);
        DoorPrefab("Door_KeyLocked", ConnectionKind.KeyDoor);
        DoorPrefab("Door_Knowledge", ConnectionKind.KnowledgeDoor);
        DoorPrefab("Door_KeyAndKnowledge", ConnectionKind.KeyAndKnowledgeDoor);
        DoorPrefab("Door_SealedStair", ConnectionKind.SealedStairwell);
    }

    static void CarvingPrefab(SubjectArea s)
    {
        string g = GlowKey(s);
        Prefab("Carving_" + s, t =>
        {
            Piece(t, "Slab", "Box", "stoneDark", V(0, 0, 0.09f), V(2f, 2f, 0.18f), col: false);
            System.Action<string, string, float, float, float, float, float> Sq = (n, m, cx, cy, w, hh, z) =>
                Piece(t, n, "Box", m, V(cx, cy - hh / 2f, 0.18f + z), V(w, hh, 0.04f), col: false);
            switch (s)
            {
                case SubjectArea.Mathematics:
                    Sq("a", g, 0, 1, 1.6f, 1.6f, 0f); Sq("b", "stoneDark", 0, 1, 1.3f, 1.3f, 0.02f);
                    Sq("c", g, 0, 1, 1.0f, 1.0f, 0.04f); Sq("d", "stoneDark", 0, 1, 0.7f, 0.7f, 0.06f);
                    Sq("e", g, 0, 1, 0.3f, 0.3f, 0.08f);
                    break;
                case SubjectArea.Science:
                    Piece(t, "Hex1", "Hex", g, V(0, 1, 0.2f), V(1.6f, 0.04f, 1.6f), V(90, 0, 0), false);
                    Piece(t, "Hex2", "Hex", "stoneDark", V(0, 1, 0.22f), V(1.25f, 0.04f, 1.25f), V(90, 0, 0), false);
                    Piece(t, "Hex3", "Hex", g, V(0, 1, 0.24f), V(0.8f, 0.04f, 0.8f), V(90, 0, 0), false);
                    Sq("dotL", "stoneDark", -0.25f, 1.1f, 0.15f, 0.15f, 0.08f); Sq("dotR", "stoneDark", 0.25f, 0.9f, 0.15f, 0.15f, 0.08f);
                    break;
                case SubjectArea.History:
                    Sq("top", g, 0, 1.6f, 1.3f, 0.18f, 0); Sq("c1", g, -0.45f, 1.0f, 0.2f, 0.9f, 0);
                    Sq("c2", g, 0, 1.0f, 0.2f, 0.9f, 0); Sq("c3", g, 0.45f, 1.0f, 0.2f, 0.9f, 0);
                    Sq("base", g, 0, 0.4f, 1.4f, 0.2f, 0);
                    break;
                default: // English: runic strokes
                    Sq("v1", g, -0.4f, 1.0f, 0.14f, 1.4f, 0);
                    Piece(t, "s1", "Box", g, V(-0.33f, 1.35f, 0.2f), V(0.14f, 0.7f, 0.04f), V(0, 0, -50), false);
                    Piece(t, "s2", "Box", g, V(-0.33f, 0.95f, 0.2f), V(0.14f, 0.7f, 0.04f), V(0, 0, -50), false);
                    Sq("v2", g, 0.6f, 1.0f, 0.14f, 1.4f, 0);
                    Piece(t, "x1", "Box", g, V(0.15f, 0.4f, 0.2f), V(0.14f, 1.1f, 0.04f), V(0, 0, -35), false);
                    Piece(t, "x2", "Box", g, V(0.95f, 0.4f, 0.2f), V(0.14f, 1.1f, 0.04f), V(0, 0, 35), false);
                    break;
            }
        });
    }

    static void BookshelfBuild(Transform t, bool damaged)
    {
        var g = Empty(t, "Body", Vector3.zero, 0);
        if (damaged) g.localRotation = Quaternion.Euler(0, 0, -7f);
        Piece(g, "SideL", "Box", "woodDark", V(-0.94f, 0, 0), V(0.12f, 3.4f, 0.6f), col: false);
        Piece(g, "SideR", "Box", "woodDark", V(0.94f, 0, 0), V(0.12f, 3.4f, 0.6f), col: false);
        Piece(g, "Back", "Box", "wood", V(0, 0, -0.25f), V(1.76f, 3.4f, 0.1f), col: false);
        string[] bk = { "bookRed", "bookBlue", "bookGreen", "parchment" };
        float[] ys = { 0.15f, 0.95f, 1.75f, 2.55f, 3.32f };
        for (int s = 0; s < ys.Length; s++)
        {
            if (damaged && (s == 2 || s == 4)) continue;
            Piece(g, "Shelf" + s, "Box", "wood", V(0, ys[s], 0), V(1.76f, 0.08f, 0.55f), col: false);
            if (s == 4) continue;
            for (int i = 0; i < 5; i++)
            {
                if (damaged && (i + s) % 3 == 0) continue;
                float hgt = 0.45f + ((i * 37 + s * 11) % 5) * 0.06f;
                Piece(g, "Book" + s + "_" + i, "Box", bk[(i + s) % 4], V(-0.7f + i * 0.34f, ys[s] + 0.08f, 0.02f), V(0.22f, hgt, 0.34f), col: false);
            }
        }
        if (damaged)
            for (int i = 0; i < 3; i++)
                Piece(t, "FallenBook" + i, "Box", bk[i], V(0.6f + i * 0.3f, 0, 0.55f + i * 0.1f), V(0.4f, 0.08f, 0.28f), Y(20 * i), false);
        var bc = t.gameObject.AddComponent<BoxCollider>();
        bc.center = V(0, 1.7f, 0); bc.size = V(2f, 3.4f, 0.6f);
    }

    static void CorridorShell(Transform t, bool alcove)   // 5 long (Z), 5 wide interior, 6 tall
    {
        Piece(t, "Floor", "Box", "floor", V(0, -0.5f, 0), V(7f, 0.5f, SEG));
        Piece(t, "Ceiling", "Box", "stoneDark", V(0, H, 0), V(7f, 0.6f, SEG));
        Piece(t, "Beam", "Box", "stoneDark", V(0, 5.6f, 0), V(5f, 0.4f, 0.5f), col: false);
        foreach (int sx in new[] { -1, 1 })
        {
            if (!alcove) Piece(t, "Wall", "Box", "stone", V(sx * 3f, 0, 0), V(1, H, SEG));
            else
            {
                Piece(t, "WallA", "Box", "stone", V(sx * 3f, 0, -1.75f), V(1, H, 1.5f));
                Piece(t, "WallB", "Box", "stone", V(sx * 3f, 0, 1.75f), V(1, H, 1.5f));
                Piece(t, "Sill", "Box", "stone", V(sx * 3f, 0, 0), V(1, 1f, 2f));
                Piece(t, "Header", "Box", "stone", V(sx * 3f, 3.5f, 0), V(1, 2.5f, 2f));
                Piece(t, "Back", "Box", "stoneDark", V(sx * 3.25f, 1f, 0), V(0.5f, 2.5f, 2f));
            }
            Piece(t, "Skirting", "Box", "stoneDark", V(sx * 2.4f, 0, 0), V(0.2f, 0.4f, SEG), col: false);
            Piece(t, "Cornice", "Box", "stoneLight", V(sx * 2.35f, 5.6f, 0), V(0.3f, 0.35f, SEG), col: false);
        }
    }

    static void DoorPrefab(string name, ConnectionKind kind)
    {
        Prefab(name, t =>
        {
            Inst("Archway", t, Vector3.zero);
            var lamp = Piece(t, "LockIndicator", "Box", kind == ConnectionKind.OpenArch ? "lockGreen" : "lockRed", V(0, 5.35f, 0.5f), V(0.35f, 0.35f, 0.15f), col: false);
            var prompt = Empty(t, "InteractionPrompt", V(0, 1.6f, 1.4f), 0);
            var slot = Empty(t, "SymbolSlot", V(0, 3.4f, 0.25f), 0);
            var mount = t.gameObject.AddComponent<LayoutDoorMount>();
            mount.kind = kind; mount.lockIndicator = lamp.GetComponent<Renderer>(); mount.promptPoint = prompt; mount.symbolSlot = slot;
            var leaves = new List<Transform>();

            if (kind == ConnectionKind.SealedStairwell)
            {
                var h = Empty(t, "Hinge_Gate", V(-2.5f, 0, 0), 0); leaves.Add(h);
                Piece(h, "Slab", "Box", "stoneDark", V(2.5f, 0, 0), V(5f, 5.2f, 0.7f));
                Piece(h, "Band1", "Box", "iron", V(2.5f, 1.4f, 0), V(5f, 0.25f, 0.8f), col: false);
                Piece(h, "Band2", "Box", "iron", V(2.5f, 3.6f, 0), V(5f, 0.25f, 0.8f), col: false);
                Piece(h, "SubjectGlowRune", "Box", "crystal", V(2.5f, 2.5f, 0.36f), V(2.4f, 0.15f, 0.06f), col: false);
                Piece(h, "SubjectGlowRuneV", "Box", "crystal", V(2.5f, 1.5f, 0.36f), V(0.15f, 2.1f, 0.06f), col: false);
            }
            else if (kind != ConnectionKind.OpenArch)
            {
                bool stone = kind == ConnectionKind.KnowledgeDoor;
                string lm = stone ? "stoneDark" : "wood";
                foreach (int sgn in new[] { -1, 1 })
                {
                    var h = Empty(t, sgn < 0 ? "Hinge_L" : "Hinge_R", V(2.5f * sgn, 0, 0), 0); leaves.Add(h);
                    float cx = -sgn * 1.225f;
                    Piece(h, "Leaf", "Box", lm, V(cx, 0, 0), V(2.45f, 5.0f, 0.4f));
                    Piece(h, "BandLow", "Box", "iron", V(cx, 1.0f, 0), V(2.45f, 0.2f, 0.46f), col: false);
                    Piece(h, "BandHigh", "Box", "iron", V(cx, 3.8f, 0), V(2.45f, 0.2f, 0.46f), col: false);
                    if (kind != ConnectionKind.KeyDoor)
                        Piece(h, "SubjectGlow" + (sgn < 0 ? "L" : "R"), "Box", "glowNeutral", V(cx, 1.4f, 0.2f), V(0.16f, 1.8f, 0.05f), col: false);
                }
                if (kind == ConnectionKind.KeyDoor || kind == ConnectionKind.KeyAndKnowledgeDoor)
                {
                    Piece(leaves[1], "LockPlate", "Box", "iron", V(-2.8f, 1.9f, 0.22f), V(0.6f, 0.8f, 0.1f), col: false);
                    Piece(leaves[1], "Keyhole", "Box", "pit", V(-2.8f, 2.1f, 0.28f), V(0.1f, 0.3f, 0.06f), col: false);
                }
            }
            mount.leaves = leaves.ToArray();
        });
    }

    // ================================================================= WALLS / CHAMBERS / HALLS / STAIRS
    /// <summary>Wall run centred on 'c' (floor level). outYaw = direction the wall faces OUT of the room.
    /// opening = prefab name placed in a 6.6-wide gap (front faces into the room), or null for solid.</summary>
    static GameObject WallRun(Transform p, string name, Vector3 c, float outYaw, float len, float h, string opening)
    {
        var g = Empty(p, name, c, outYaw);
        System.Action<float, float> part = (l, x) =>
        {
            Inst("Wall_Unit", g, V(x, 0, 0), 0, V(l, 1, 1));
            if (h > H) Piece(g, "Top", "Box", "stone", V(x, H, 0), V(l, h - H, 1f));
        };
        if (opening == null) { part(len, 0); return null; }
        float sw = (len - 6.6f) / 2f, off = 3.3f + sw / 2f;
        part(sw, -off); part(sw, off);
        if (h > H) Piece(g, "TopFill", "Box", "stone", V(0, H, 0), V(6.6f, h - H, 1f));
        Piece(g, "Threshold", "Box", "floor", V(0, -0.5f, 0), V(6.6f, 0.5f, 1f));
        var door = Inst(opening, g, Vector3.zero, 180f);

        // Ensure the instantiated doorway has its required marker.
        var mount = door.GetComponent<LayoutDoorMount>();

        if (mount == null)
        {
            mount = door.AddComponent<LayoutDoorMount>();
            Debug.LogWarning(
                $"[Archives] Added missing LayoutDoorMount to generated doorway: {opening}"
            );
        }

        return door;
    }

    static LayoutRoom Chamber(Transform p, string id, RoomKind rk, SubjectArea s, int level, Vector3 center, float size, float h, Dictionary<int, string> ops, bool pit = false)
    {
        lastDoors.Clear();
        var root = Empty(p, id, center, 0);
        var room = MakeRoom(root, id, id, rk, s, level, V(size, h, size), V(0, h / 2f, 0));
        float half = size / 2f;
        if (!pit) Piece(root, "Floor", "Box", "floor", V(0, -0.5f, 0), V(size + 2f, 0.5f, size + 2f));
        else
        {
            Piece(root, "PitFloor", "Box", "pit", V(0, -6.5f, 0), V(size + 2f, 0.5f, size + 2f));
            Piece(root, "HazardSurface", "Box", "hazard", V(0, -6f, 0), V(size, 0.04f, size), col: false);
            var kv = Empty(root, "KillVolume", V(0, -5f, 0), 0);
            var bc = kv.gameObject.AddComponent<BoxCollider>(); bc.isTrigger = true; bc.size = V(size, 2f, size);
            kv.gameObject.AddComponent<LayoutInteraction>().kind = InteractionKind.Hazard;
            for (int d = 0; d < 4; d++)
                Piece(root, "WallSkirt" + d, "Box", "stoneDark", Dir(d * 90f) * (half + 0.5f) + V(0, -6, 0),
                      V(d % 2 == 0 ? size + 2f : 1f, 6f, d % 2 == 0 ? 1f : size + 2f));
        }
        Piece(root, "Ceiling", "Box", "stoneDark", V(0, h, 0), V(size + 2f, 0.6f, size + 2f));
        for (int d = 0; d < 4; d++)
        {
            string op; ops.TryGetValue(d, out op);
            var door = WallRun(root, "Wall_" + d, Dir(d * 90f) * (half + 0.5f), d * 90f, size + 2f, h, op);
            if (door != null) lastDoors[d] = door;
        }
        return room;
    }

    static void Hall(Transform p, Vector3 a, Vector3 b, string name)
    {
        Vector3 d = b - a; float len = d.magnitude; float yaw = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg;
        var g = Empty(p, name, (a + b) * 0.5f, yaw);
        Piece(g, "Floor", "Box", "floor", V(0, -0.5f, 0), V(7f, 0.5f, len));
        float inner = Mathf.Max(1f, len - 2f);               // stay clear of the 1-thick chamber walls
        Piece(g, "Ceiling", "Box", "stoneDark", V(0, H, 0), V(7f, 0.6f, inner));
        Piece(g, "WallL", "Box", "stone", V(-3f, 0, 0), V(1, H, inner));
        Piece(g, "WallR", "Box", "stone", V(3f, 0, 0), V(1, H, inner));
        Inst("CrystalLamp", g, V(-2.45f, 2.6f, 0), 90);
    }

    /// <summary>Modular stair flight. 'top' is the world position of the HIGH end; yawDown = direction of descent.
    /// Each module = 6 steps (3 m rise, 6 m run).</summary>
    static void StairFlight(Transform p, Vector3 top, float yawDown, int modules, bool roofed)
    {
        var g = Empty(p, "StairFlight", top, yawDown);
        float lf = 6f * modules, dr = 3f * modules;
        for (int k = 0; k < modules; k++) Inst("StairModule", g, V(0, -3f * (k + 1), 6f * (k + 1)), 180f);
        float bot = roofed ? -dr - 1f : -dr - 0.5f, topY = roofed ? 7f : 0.5f;
        foreach (int sx in new[] { -1, 1 })
            Piece(g, "ShaftWall", "Box", "stone", V(sx * 3f, bot, lf / 2f), V(1, topY - bot, lf));
        if (roofed)
        {
            float ang = Mathf.Atan2(dr, lf) * Mathf.Rad2Deg;
            float len = Mathf.Sqrt(lf * lf + dr * dr) + 1f;
            Piece(g, "Roof", "Box", "stoneDark", V(0, 6f - dr / 2f, lf / 2f), V(7f, 0.6f, len), V(ang, 0, 0));
        }
    }

    // ---- graph builder shared by dungeons / Forgotten Archives / Vault -------------------------
    class Node
    {
        public string id, kind; public float size = 12f, h = 6.5f; public Vector3 pos; public bool pit;
        public RoomKind rk = RoomKind.DungeonChamber; public SubjectArea subj; public int level = -1;
        public int parent = -1, dir;
        public LayoutRoom room; public Dictionary<int, string> ops = new Dictionary<int, string>();
        public Dictionary<int, GameObject> doors = new Dictionary<int, GameObject>();
    }
    class Lk { public int a, b, dir; public string oa = "Archway", ob = "Archway"; }

    static List<Node> TreeLayout(string prefix, params object[][] spec)   // {kind, size, parent, dir}
    {
        var nodes = new List<Node>();
        for (int i = 0; i < spec.Length; i++)
        {
            var n = new Node { kind = (string)spec[i][0], size = (float)spec[i][1], parent = (int)spec[i][2], dir = (int)spec[i][3] };
            n.id = prefix + "_" + i + "_" + n.kind; n.pit = n.kind.StartsWith("Pit");
            n.pos = i == 0 ? Vector3.zero : nodes[n.parent].pos + Dir(n.dir * 90f) * (nodes[n.parent].size / 2f + HALL + n.size / 2f);
            nodes.Add(n);
        }
        return nodes;
    }

    static List<Lk> TreeLinks(List<Node> nodes)
    {
        var l = new List<Lk>();
        for (int i = 0; i < nodes.Count; i++) if (nodes[i].parent >= 0) l.Add(new Lk { a = nodes[i].parent, b = i });
        return l;
    }

    static void BuildGraph(Transform frame, Transform connParent, List<Node> nodes, List<Lk> links)
    {
        foreach (var l in links)
        {
            Vector3 d = nodes[l.b].pos - nodes[l.a].pos;
            l.dir = Mathf.Abs(d.x) > Mathf.Abs(d.z) ? (d.x > 0 ? 1 : 3) : (d.z > 0 ? 0 : 2);
            nodes[l.a].ops[l.dir] = l.oa; nodes[l.b].ops[(l.dir + 2) % 4] = l.ob;
        }
        foreach (var n in nodes)
        {
            n.room = Chamber(frame, n.id, n.rk, n.subj, n.level, n.pos, n.size, n.h, n.ops, n.pit);
            n.doors = new Dictionary<int, GameObject>(lastDoors);
        }
        foreach (var l in links)
        {
            var A = nodes[l.a]; var B = nodes[l.b]; Vector3 dv = Dir(l.dir * 90f);
            Vector3 pa = A.pos + dv * (A.size / 2f), pb = B.pos - dv * (B.size / 2f);
            Hall(frame, pa, pb, "Hall_" + A.id + "_to_" + B.id);
            GameObject door = A.doors.ContainsKey(l.dir) && l.oa.StartsWith("Door") ? A.doors[l.dir] : (B.doors.ContainsKey((l.dir + 2) % 4) && l.ob.StartsWith("Door") ? B.doors[(l.dir + 2) % 4] : null);
            ConnectionKind k = KindOf(l.oa.StartsWith("Door") ? l.oa : l.ob);
            Connect(connParent, A.id + "__" + B.id, A.room, B.room, k, frame.TransformPoint((pa + pb) * 0.5f), frame.TransformDirection(dv), SubjectArea.None, MountOf(door));
        }
    }

    // ================================================================= SCATTER decoration
    static void Scatter(Transform room, float size, float h, int seed, int count, string[] pool, int wallMask = 15)
    {
        var rnd = new System.Random(seed);
        float half = size / 2f;
        for (int n = 0; n < count; n++)
        {
            int d; int g0 = 0;
            do { d = rnd.Next(4); g0++; } while ((wallMask & (1 << d)) == 0 && g0 < 50);
            float tt = 0; int guard = 0;
            do { tt = (float)(rnd.NextDouble() * 2 - 1) * (half - 1.4f); guard++; } while (Mathf.Abs(tt) < 3.9f && guard < 25);
            if (Mathf.Abs(tt) < 3.9f) continue;                        // never block doorways
            string item = pool[rnd.Next(pool.Length)];
            Vector3 dir = Dir(d * 90f), tan = Dir(d * 90f + 90f);
            float yaw = d * 90f + 180f + (float)(rnd.NextDouble() * 30 - 15);
            Vector3 pos;
            if (item == "HangingRoots") pos = dir * (half - 0.2f) + tan * tt + V(0, h, 0);
            else if (item == "Banner" || item == "BookshelfDamaged") { pos = dir * (half - 0.35f) + tan * tt; yaw = d * 90f + 180f; if (item == "Banner") pos.y = 2.0f; }
            else pos = dir * (half - 0.9f) + tan * tt;
            var go = Inst(item, room, pos, yaw);
            if (item == "Banner") SetMat(go, "Cloth", BannerKey(Subs[rnd.Next(4)]));
        }
    }

    static readonly string[] AgedPool = { "MossPatch", "CrystalCluster", "HangingRoots", "Plants", "Scrolls", "TabletBroken", "BookshelfDamaged", "FallenPillar", "Statue", "StoryProp", "MossPatch", "HangingRoots" };
    static readonly string[] LightPool = { "MossPatch", "CrystalCluster", "HangingRoots", "Plants", "Scrolls", "TabletBroken" };

    // ================================================================= STAGE 1: SYNTHESIS
    static void BuildHub(Transform l0)
    {
        float R = HUB_A / Mathf.Cos(22.5f * Mathf.Deg2Rad);
        var hub = Empty(l0, "Synthesis", Vector3.zero, 0);
        hubRoom = MakeRoom(hub, "SYN", "Synthesis", RoomKind.Hub, SubjectArea.None, 0, V(HUB_A * 2f, HUB_H, HUB_A * 2f), V(0, HUB_H / 2f, 0));
        Piece(hub, "Floor", "Oct", "floor", V(0, -0.5f, 0), V(2 * R + 2f, 0.5f, 2 * R + 2f));
        Piece(hub, "Ceiling", "Oct", "stoneDark", V(0, HUB_H, 0), V(2 * R + 2f, 0.6f, 2 * R + 2f));

        // distinctive raised central platform + inlay
        Piece(hub, "Platform", "Oct", "stoneLight", V(0, 0, 0), V(11f, 0.25f, 11f));
        Piece(hub, "InlayRing", "Oct", "gold", V(0, 0.25f, 0), V(9f, 0.04f, 9f), col: false);
        Piece(hub, "InlayStar", "Oct", "stoneDark", V(0, 0.29f, 0), V(8.4f, 0.04f, 8.4f), Y(22.5f), false);
        Piece(hub, "InlayCore", "Oct", "gold", V(0, 0.33f, 0), V(4.4f, 0.04f, 4.4f), col: false);
        for (int s = 0; s < 4; s++)   // colour-coded floor lines = navigation
            Piece(hub, "NavLine_" + Subs[s], "Box", GlowKey(Subs[s]), Dir(s * 90f) * 7.4f + V(0, 0.01f, 0), V(0.6f, 0.04f, 3.8f), Y(s * 90f), false);
        Piece(hub, "NavLine_Surface", "Box", "glowNeutral", Dir(225f) * 7.4f + V(0, 0.01f, 0), V(0.4f, 0.04f, 3.8f), Y(225f), false);
        Piece(hub, "NavLine_Stairs", "Box", "crystal", Dir(45f) * 7.4f + V(0, 0.01f, 0), V(0.4f, 0.04f, 3.8f), Y(45f), false);

        // walls + 6 openings (4 subjects, surface, sealed stairwell); 2 solid faces hold the stations
        float L = 2 * HUB_A * Mathf.Tan(22.5f * Mathf.Deg2Rad) + 1.2f;
        for (int i = 0; i < 8; i++)
        {
            float th = i * 45f; string op = null;
            if (i % 2 == 0 || i == 5) op = "Door_OpenArch"; else if (i == 1) op = "Door_SealedStair";
            var door = WallRun(hub, "Wall_" + i, Dir(th) * (HUB_A + 0.5f), th, L, HUB_H, op);
            if (door == null) continue;
            hubDoors[i] = door;
            if (i % 2 == 0)
            {
                var sub = Subs[i / 2];
                if (door == null)
                {
                    Debug.LogError(
                        $"[Archives] Failed to create hub doorway for {sub} at wall {i}."
                    );
                    continue;
                }
                var doorMount = door.GetComponent<LayoutDoorMount>();
                if (doorMount == null)
                {
                    Debug.LogError(
                        $"[Archives] Doorway for {sub} is missing LayoutDoorMount."
                    );
                    continue;
                }
                doorMount.subject = sub;
                Inst("Carving_" + sub, hub, Dir(th) * (HUB_A - 0.02f) + V(0, 6.05f, 0), th + 180f, V(0.9f, 0.9f, 0.9f));
                foreach (int sx in new[] { -1, 1 })
                {
                    var b = Inst("Banner", hub, Dir(th) * (HUB_A - 0.03f) + Dir(th + 90f) * (sx * 2.15f) + V(0, 6.0f, 0), th + 180f, V(1f, 0.55f, 1f));
                    SetMat(b, "Cloth", BannerKey(sub));
                }
                Lamp(hub, Dir(th) * 8.2f + V(0, 4.5f, 0), SubjColor(sub), 2.0f, 8f);
            }
            if (i == 1) TintDoor(door, SubjectArea.None);
        }
        for (int k = 0; k < 8; k++)   // large stone pillars in the vertices
            Inst("Pillar", hub, Dir(22.5f + 45f * k) * (R - 1.3f), 0, V(1.15f, HUB_H / H, 1.15f));

        // knowledge repository (centre)
        var repo = Empty(hub, "KnowledgeRepository", Vector3.zero, 0);
        Piece(repo, "Base", "Oct", "stoneDark", V(0, 0.25f, 0), V(3.0f, 0.5f, 3.0f));
        Piece(repo, "Shaft", "Oct", "stone", V(0, 0.75f, 0), V(1.6f, 1.0f, 1.6f));
        Piece(repo, "Crystal", "Crystal", "crystal", V(0, 1.75f, 0), V(1.5f, 3.2f, 1.5f));
        for (int k = 0; k < 4; k++)
            Piece(repo, "Shard" + k, "Crystal", "crystal", Dir(k * 90f + 45f) * 1.6f + V(0, 0.75f, 0), V(0.4f, 1.1f, 0.4f), V(0, k * 40f, k % 2 == 0 ? 10 : -10), false);
        Piece(repo, "RuneRing", "Oct", "gold", V(0, 3.1f, 0), V(2.6f, 0.06f, 2.6f), col: false).AddComponent<LayoutSpinner>();
        Lamp(repo, V(0, 3f, 0), HexC("#7fe9ff"), 3f, 18f);
        Interact(repo, "KnowledgeRepository_Interact", V(0, 0, 2.2f), InteractionKind.KnowledgeRepository);

        // upgrade station (SE alcove, ring of free floor around it)
        var up = Empty(hub, "UpgradeStation", Dir(135f) * 7.4f, 315f);
        Piece(up, "Ring", "Oct", "stoneDark", V(0, 0, 0), V(5.2f, 0.04f, 5.2f), col: false);
        Piece(up, "Base", "Box", "stoneDark", V(0, 0, 0), V(3.2f, 0.7f, 1.6f));
        Piece(up, "Anvil", "Box", "iron", V(0, 0.7f, 0), V(1.8f, 0.35f, 0.8f));
        Piece(up, "Crystal", "Crystal", "crystal", V(0, 1.05f, 0), V(0.5f, 0.9f, 0.5f), col: false);
        Lamp(up, V(0, 2f, 0.6f), HexC("#ffd27a"), 2f, 8f);
        Interact(up, "UpgradeStation_Interact", V(0, 0, 1.6f), InteractionKind.UpgradeStation);

        // objective display (NW wall)
        var ob = Empty(hub, "ObjectiveBoard", Dir(315f) * (HUB_A - 0.45f), 135f);
        Piece(ob, "Stone", "Box", "stone", V(0, 0, 0), V(4f, 3.4f, 0.5f));
        Piece(ob, "Display", "Box", "glowNeutral", V(0, 0.4f, 0.27f), V(3.4f, 2.6f, 0.06f), col: false);
        Interact(ob, "ObjectiveBoard_Interact", V(0, 0, 1.8f), InteractionKind.ObjectiveBoard);

        Lamp(hub, V(0, 6.5f, 0), HexC("#ffe6bf"), 3.2f, 24f);
        for (int k = 0; k < 4; k++) Spawn(hub, "PlayerSpawn" + k, Dir(22.5f + 90f * k) * 6.3f, 22.5f + 90f * k + 180f, SpawnKind.Player, k == 0 ? 2 : 0);
    }

    // ================================================================= STAGE 2: CORRIDORS
    static void BuildCorridors(Transform l0)
    {
        for (int s = 0; s < 4; s++)
        {
            var sub = Subs[s]; float th = s * 90f;
            var c = Empty(l0, "Corridor_" + sub, Dir(th) * (HUB_A + 1f), th);
            float len = SEG * CORR_SEGS;
            var cor = MakeRoom(c, "COR_" + SubId[s], "Corridor to " + SubTitle[s], RoomKind.Corridor, sub, 0, V(7f, 6.6f, len), V(0, 3.3f, len / 2f));
            for (int k = 0; k < CORR_SEGS; k++) Inst(k == 1 ? "Corridor_Alcove" : "Corridor_Pillared", c, V(0, 0, SEG / 2f + SEG * k));
            for (int k = 0; k < CORR_SEGS; k++)
                foreach (int sx in new[] { -1, 1 })
                    foreach (float dz in new[] { -1.65f, 1.65f })
                        Inst("Carving_" + sub, c, V(sx * 2.48f, 3.6f, SEG / 2f + SEG * k + dz), -sx * 90f * -1f, V(0.8f, 0.8f, 0.8f)).transform.localRotation = Quaternion.Euler(0, sx < 0 ? 90 : -90, 0);
            DressCorridor(c, sub);
            Connect(connRoot, "SYN__COR_" + SubId[s], hubRoom, cor, ConnectionKind.OpenArch, Dir(th) * (HUB_A + 0.5f), Dir(th), sub, MountOf(hubDoors[s * 2]));
        }
    }

    static void DressCorridor(Transform c, SubjectArea sub)
    {
        float len = SEG * CORR_SEGS;
        switch (sub)
        {
            case SubjectArea.Mathematics:   // symmetrical geometric floor inlay
                for (int k = 0; k < 15; k++)
                {
                    if (k % 2 == 0) Piece(c, "Tile" + k, "Box", k % 4 == 0 ? "glowMathematics" : "gold", V(0, 0.01f, k + 0.5f), V(0.55f, 0.03f, 0.55f), Y(45f), false);
                    else foreach (int sx in new[] { -1, 1 }) Piece(c, "TileS" + k + sx, "Box", "stoneLight", V(sx * 1.0f, 0.01f, k + 0.5f), V(0.5f, 0.03f, 0.5f), col: false);
                }
                break;
            case SubjectArea.Science:       // crystals, specimens, spinning gears
                for (int k = 0; k < 3; k++)
                {
                    Inst("CrystalCluster", c, V(-1.95f, 0, 1.0f + 5 * k), 0, V(0.8f, 0.8f, 0.8f));
                    Inst("CrystalCluster", c, V(1.95f, 0, 4.0f + 5 * k), 0, V(0.7f, 0.7f, 0.7f));
                    foreach (int sx in new[] { -1, 1 })
                        Piece(c, "Gear" + k + sx, "Oct", "iron", V(sx * 2.35f, 4.7f, 2.5f + 5 * k + (sx > 0 ? 1.4f : -1.4f)), V(1.2f, 0.12f, 1.2f), V(0, 0, sx > 0 ? -90f : 90f), false)
                            .AddComponent<LayoutSpinner>().degreesPerSecond = sx * 25f;
                }
                foreach (float z in new[] { 4.4f, 10.6f })
                {
                    Inst("Pedestal", c, V(z < 7 ? -1.9f : 1.9f, 0, z));
                    Piece(c, "Specimen", "Crystal", "crystal", V(z < 7 ? -1.9f : 1.9f, 1.15f, z), V(0.4f, 0.7f, 0.4f), col: false);
                }
                break;
            case SubjectArea.History:       // inscriptions, relics, a timeline along the wall
                Piece(c, "TimelineBar", "Box", "glowHistory", V(2.47f, 1.3f, len / 2f), V(0.05f, 0.12f, len), col: false);
                for (int i = 0; i < 6; i++) Piece(c, "TimelineMark" + i, "Box", "gold", V(2.47f, 1.0f, 1.25f + 2.5f * i), V(0.1f, 0.5f, 0.12f), col: false);
                Inst("StoneTablet", c, V(-2.1f, 0, 4.3f), 90);
                Inst("StoneTablet", c, V(-2.1f, 0, 10.9f), 90);
                Inst("Pedestal", c, V(1.9f, 0, 12.4f));
                Piece(c, "Relic", "TaperUp", "gold", V(1.9f, 1.15f, 12.4f), V(0.5f, 0.5f, 0.5f), col: false);
                break;
            default:                         // English: runes, scroll shelves
                for (int k = 0; k < 10; k++)
                    foreach (int sx in new[] { -1, 1 })
                        Piece(c, "Rune" + k + sx, "Box", "glowEnglish", V(sx * 1.7f, 0.01f, 0.8f + k * 1.5f), V(0.25f, 0.03f, 0.25f), Y(k * 23f), false);
                Inst("Bookshelf", c, V(-2.2f, 0, 4.1f), 90);
                Inst("Bookshelf", c, V(2.2f, 0, 10.9f), -90);
                break;
        }
    }

    // ================================================================= STAGE 3+4: SUBJECT ROOMS
    static void BuildSubjectRooms(Transform l0)
    {
        string[] restricted = { "Door_Knowledge", "Door_KeyLocked", "Door_KeyAndKnowledge", "Door_Knowledge" };
        for (int s = 0; s < 4; s++)
        {
            var sub = Subs[s]; float th = s * 90f; string id = SubId[s];
            var r = Empty(l0, "Room_" + sub, Dir(th) * (HUB_A + 1f + SEG * CORR_SEGS + 1f + ROOM / 2f), th);   // local +Z = away from hub
            var room = Chamber(r, id, RoomKind.SubjectRoom, sub, 0, Vector3.zero, ROOM, ROOM_H, new Dictionary<int, string> { { 2, "Door_OpenArch" }, { 0, restricted[s] } });
            room.displayName = SubTitle[s]; subjectRooms[id] = room;
            var rt = room.transform;
            TintDoor(lastDoors[0], sub);
            var restrictedDoor = lastDoors[0];
            MountOf(lastDoors[2]).subject = sub;
            Connect(connRoot, "COR_" + id + "__" + id, Rooms.Find(x => x.roomId == "COR_" + id), room, ConnectionKind.OpenArch, r.TransformPoint(V(0, 0, -7.5f)), r.TransformDirection(Vector3.forward), sub, MountOf(lastDoors[2]));
            Spawn(rt, "PlayerSpawn", V(0, 0, -4.5f), 0, SpawnKind.Player, 3 + s);

            // common architecture
            foreach (int sx in new[] { -1, 1 })
                foreach (int sz in new[] { -1, 1 })
                {
                    Inst("Pillar", rt, V(sx * 4.4f, 0, sz * 5.0f));
                    Inst("CrystalLamp", rt, V(sx * 5.6f, 3.9f, sz * 6.9f), sz > 0 ? 180 : 0);
                }
            Lamp(rt, V(0, 5.5f, 0), SubjColor(sub), 2.6f, 16f);

            // dungeon connection points: 2 on each side wall (4 total)
            int n = 0;
            foreach (int sx in new[] { -1, 1 })
                foreach (float z in new[] { -3.5f, 3.0f })
                {
                    n++;
                    var portal = Inst("DungeonPortal", rt, V(sx * 6.5f, 0, z), sx < 0 ? 90f : -90f);
                    SetMat(portal, "SubjectGlow", GlowKey(sub));
                    var cn = Connect(connRoot, id + "_DUNGEON_" + n, room, null, ConnectionKind.DungeonPortal, portal.transform.position + portal.transform.forward * 1.5f, -portal.transform.forward, sub);
                    cn.pointA.position = portal.transform.position + portal.transform.forward * 1.9f;
                    cn.pointB.position = portal.transform.position;
                }

            switch (sub)
            {
                case SubjectArea.Mathematics: DressMath(rt); break;
                case SubjectArea.Science: DressScience(rt); break;
                case SubjectArea.History: DressHistory(rt); break;
                default: DressEnglish(rt); break;
            }
            Scatter(rt, ROOM, ROOM_H, 100 + s, 6, LightPool, 5);

            // restricted archive behind the north door
            var vs = Empty(r, id + "_RESTRICTED", V(0, 0, 8f), 0);
            var vroom = MakeRoom(vs, id + "_RESTRICTED", SubTitle[s] + " - Restricted Archive", RoomKind.RestrictedArchive, sub, 0, V(7f, 6.6f, 7f), V(0, 3.3f, 3.5f));
            Piece(vs, "Floor", "Box", "floor", V(0, -0.5f, 0), V(7f, 0.5f, 7f)); Piece(vs, "Ceiling", "Box", "stoneDark", V(0, H, 0), V(7f, 0.6f, 7f));
            Piece(vs, "WallL", "Box", "stone", V(-3f, 0, 0), V(1, H, 7f)); Piece(vs, "WallR", "Box", "stone", V(3f, 0, 0), V(1, H, 7f));
            Piece(vs, "WallEnd", "Box", "stone", V(0, 0, 7f), V(7f, H, 1));
            Inst("Pedestal", vs, V(0, 0, 4.5f)); Piece(vs, "Relic", "Crystal", GlowKey(sub), V(0, 1.15f, 4.5f), V(0.5f, 0.9f, 0.5f), col: false);
            Inst("Bookshelf", vs, V(-2.3f, 0, 5.5f), 90); Inst("Bookshelf", vs, V(2.3f, 0, 5.5f), -90);
            Lamp(vs, V(0, 4f, 3f), SubjColor(sub), 2f, 9f);
            Interact(vs, "RestrictedArchiveReward", V(0, 0, 3.2f), InteractionKind.Reward, sub);
            Connect(connRoot, id + "__" + id + "_RESTRICTED", room, vroom, KindOf(restricted[s]), restrictedDoor.transform.position, r.TransformDirection(Vector3.forward), sub, MountOf(restrictedDoor));
        }
    }

    static void DressMath(Transform rt)
    {
        float[] sz = { 11f, 9.4f, 8.8f, 8.4f };
        string[] mt = { "stoneLight", "stoneDark", "gold", "stoneDark" };
        for (int i = 0; i < 4; i++) Piece(rt, "FloorSq" + i, "Box", mt[i], V(0, 0.03f * i, 0), V(sz[i], 0.03f, sz[i]), col: false);
        Piece(rt, "FloorDiamond", "Box", "glowMathematics", V(0, 0.12f, 0), V(6.2f, 0.03f, 6.2f), Y(45f), false);
        Piece(rt, "FloorDiamond2", "Box", "stoneDark", V(0, 0.15f, 0), V(5.6f, 0.03f, 5.6f), Y(45f), false);
        Piece(rt, "Dais", "Oct", "stoneLight", V(0, 0.15f, 0), V(5.8f, 0.3f, 5.8f));
        Inst("Pedestal", rt, V(0, 0.45f, 0));
        var dev = Empty(rt, "MeasureDevice", V(0, 2.1f, 0), 0); dev.gameObject.AddComponent<LayoutSpinner>().degreesPerSecond = 25f;
        Piece(dev, "Top", "Pyr", "glowMathematics", V(0, 0, 0), V(0.9f, 0.9f, 0.9f), col: false);
        Piece(dev, "Bottom", "Pyr", "glowMathematics", V(0, 0, 0), V(0.9f, 0.9f, 0.9f), V(180, 0, 0), false);
        Interact(rt, "MathStation", V(0, 0.45f, 0), InteractionKind.SubjectStation, SubjectArea.Mathematics);
        foreach (int sx in new[] { -1, 1 })
            foreach (int sz2 in new[] { -1, 1 })
            {
                Piece(rt, "Obelisk", "Pyr", "gold", V(sx * 1.9f, 0.45f, sz2 * 1.9f), V(0.6f, 1.4f, 0.6f));
                Inst("Carving_Mathematics", rt, V(sx * 5.1f, 0.9f, sz2 * 6.95f), sz2 > 0 ? 180 : 0, V(1.3f, 1.3f, 1.3f));
            }
        foreach (int sx in new[] { -1, 1 })
            Piece(rt, "RotatingRing", "Oct", "gold", V(sx * 5.1f, 5.3f, 6.8f), V(1.6f, 0.12f, 1.6f), V(90, 0, 0), false).AddComponent<LayoutSpinner>().degreesPerSecond = 30f * sx;
    }

    static void DressScience(Transform rt)
    {
        Piece(rt, "FloorRing", "Oct", "glowScience", V(0, 0.01f, 0), V(6.2f, 0.03f, 6.2f), col: false);
        Piece(rt, "FloorRing2", "Oct", "stoneDark", V(0, 0.04f, 0), V(5.6f, 0.03f, 5.6f), Y(22.5f), false);
        Inst("Desk", rt, V(0, 0, -0.4f));
        Piece(rt, "Microscope", "Crystal", "glowScience", V(0, 1.05f, -0.4f), V(0.35f, 0.6f, 0.35f), col: false);
        Interact(rt, "ResearchStation", V(0, 0, 0.9f), InteractionKind.SubjectStation, SubjectArea.Science);
        // orrery
        Piece(rt, "OrreryBase", "Oct", "stoneDark", V(-3.6f, 0, 0), V(1.6f, 0.4f, 1.6f));
        Piece(rt, "OrreryStem", "Oct", "iron", V(-3.6f, 0.4f, 0), V(0.2f, 1.3f, 0.2f));
        Piece(rt, "OrrerySun", "Ico", "glowNeutral", V(-3.6f, 1.9f, 0), V(0.6f, 0.6f, 0.6f), col: false);
        Piece(rt, "OrreryRing", "Oct", "iron", V(-3.6f, 1.9f, 0), V(1.9f, 0.02f, 1.9f), col: false);
        var o1 = Empty(rt, "Orbit1", V(-3.6f, 1.9f, 0), 0); o1.gameObject.AddComponent<LayoutSpinner>().degreesPerSecond = 35f;
        Piece(o1, "Planet", "Ico", "glowScience", V(0.9f, 0, 0), V(0.3f, 0.3f, 0.3f), col: false);
        var o2 = Empty(rt, "Orbit2", V(-3.6f, 1.9f, 0), 0); o2.gameObject.AddComponent<LayoutSpinner>().degreesPerSecond = -20f;
        Piece(o2, "Planet", "Ico", "glowHistory", V(1.5f, 0, 0), V(0.25f, 0.25f, 0.25f), col: false);
        // research-note collection area (east)
        Inst("Desk", rt, V(3.8f, 0, 0), 90);
        Inst("Scrolls", rt, V(3.8f, 1.05f, 0.3f), 20);
        Inst("StoneTablet", rt, V(4.6f, 0, -1.4f), -90, V(0.7f, 0.7f, 0.7f));
        Interact(rt, "ResearchNotes", V(3.0f, 0, 0), InteractionKind.ResearchNotes, SubjectArea.Science);
        foreach (int sx in new[] { -1, 1 })
        {
            Inst("Pedestal", rt, V(sx * 5.1f, 0, 6.2f));
            Piece(rt, "Specimen", "Crystal", "crystal", V(sx * 5.1f, 1.15f, 6.2f), V(0.4f, 0.7f, 0.4f), col: false);
            Inst("Bookshelf", rt, V(sx * 5.1f, 0, -6.65f), 0);
            Inst("Carving_Science", rt, V(sx * 5.1f, 3.55f, -6.95f), 0, V(0.7f, 0.7f, 0.7f));
            Piece(rt, "Gear", "Oct", "iron", V(sx * 5.1f, 4.8f, 6.85f), V(1.4f, 0.15f, 1.4f), V(90, 0, 0), false).AddComponent<LayoutSpinner>().degreesPerSecond = 28f * sx;
        }
    }

    static void DressHistory(Transform rt)
    {
        Piece(rt, "Dais", "Oct", "stoneLight", V(0, 0, 0), V(4.6f, 0.2f, 4.6f));
        Inst("StoneTablet", rt, V(0, 0.2f, 0), 0, V(1.6f, 1.6f, 1.6f));
        Interact(rt, "RecordStation", V(0, 0.2f, 1.8f), InteractionKind.SubjectStation, SubjectArea.History);
        Piece(rt, "TimelineBar", "Box", "glowHistory", V(0, 0.01f, -4.3f), V(0.35f, 0.03f, 3.8f), col: false);
        for (int i = 0; i < 5; i++) Piece(rt, "TimelineMark" + i, "Box", "gold", V(0, 0.01f, -6.0f + i * 0.9f), V(1.4f, 0.03f, 0.12f), col: false);
        string[] relicMesh = { "Hex", "TaperUp", "Ico", "Crystal" }; int ri = 0;
        foreach (int sx in new[] { -1, 1 })
            foreach (int sz in new[] { -1, 1 })
            {
                Inst("Pedestal", rt, V(sx * 3.3f, 0, sz * 3.3f));
                Piece(rt, "Relic" + ri, relicMesh[ri], "gold", V(sx * 3.3f, relicMesh[ri] == "Ico" ? 1.45f : 1.15f, sz * 3.3f), V(0.5f, relicMesh[ri] == "Hex" ? 0.12f : 0.5f, 0.5f), col: false);
                Interact(rt, "RelicDisplay" + ri, V(sx * 3.3f, 0, sz * 3.3f - sz * 0.8f), InteractionKind.DisplayPedestal, SubjectArea.History);
                ri++;
                // mural on the north wall
                if (sz > 0)
                {
                    var m = Empty(rt, "Mural", V(sx * 5.15f, 0.9f, 6.88f), 180f);
                    Piece(m, "Back", "Box", "parchment", V(0, 0, 0), V(3.3f, 3.0f, 0.12f), col: false);
                    Piece(m, "Hills", "Box", "mossDark", V(0, 0.1f, 0.07f), V(3.0f, 0.7f, 0.05f), col: false);
                    Piece(m, "Banner", "Box", "bannerHistory", V(-0.7f, 0.8f, 0.09f), V(0.9f, 1.4f, 0.05f), col: false);
                    Piece(m, "Tower", "Box", "stoneDark", V(0.7f, 0.8f, 0.09f), V(0.8f, 1.2f, 0.05f), col: false);
                    Piece(m, "Sun", "Ico", "gold", V(0, 2.3f, 0.1f), V(0.6f, 0.6f, 0.2f), col: false);
                }
                else Inst("StoneTablet", rt, V(sx * 5.1f, 0, -6.6f), 0);
            }
    }

    static void DressEnglish(Transform rt)
    {
        Piece(rt, "FloorRing", "Oct", "glowEnglish", V(0, 0.01f, 0), V(5.4f, 0.03f, 5.4f), col: false);
        Piece(rt, "FloorRing2", "Oct", "stoneDark", V(0, 0.04f, 0), V(4.9f, 0.03f, 4.9f), Y(22.5f), false);
        Inst("Pedestal", rt, V(0, 0, 0));
        Piece(rt, "OpenBook", "Box", "parchment", V(0, 1.2f, 0), V(0.9f, 0.08f, 0.6f), V(-15, 0, 0), false);
        var orbit = Empty(rt, "RuneOrbit", V(0, 2.3f, 0), 0); orbit.gameObject.AddComponent<LayoutSpinner>().degreesPerSecond = 40f;
        for (int k = 0; k < 4; k++) Piece(orbit, "Rune" + k, "Box", "glowEnglish", Dir(k * 90f) * 0.9f, V(0.25f, 0.25f, 0.25f), Y(k * 45f), false);
        Interact(rt, "LanguageStation", V(0, 0, 1.4f), InteractionKind.SubjectStation, SubjectArea.English);
        // letter-block puzzle (east)
        Piece(rt, "LetterStand", "Box", "stoneDark", V(3.8f, 0, 0), V(1.6f, 0.9f, 2.6f));
        for (int i = 0; i < 3; i++)
            for (int j = 0; j < 2; j++)
            {
                Piece(rt, "LetterBlock", "Box", "stoneLight", V(3.5f + j * 0.7f, 0.9f, -0.85f + i * 0.85f), V(0.6f, 0.6f, 0.6f));
                Piece(rt, "LetterRune", "Box", "glowEnglish", V(3.5f + j * 0.7f, 1.5f, -0.85f + i * 0.85f), V(0.3f, 0.02f, 0.3f), Y(i * 30f + j * 50f), false);
            }
        Interact(rt, "LetterBlockPuzzle", V(2.7f, 0, 0), InteractionKind.PuzzleSwitch, SubjectArea.English);
        // incomplete passages (west)
        Inst("TabletBroken", rt, V(-3.9f, 0, -1.3f), 90); Inst("TabletBroken", rt, V(-3.9f, 0, 1.3f), 90);
        Interact(rt, "IncompletePassage", V(-3.0f, 0, 0), InteractionKind.ReadableTablet, SubjectArea.English);
        foreach (int sx in new[] { -1, 1 })
        {
            Inst("Bookshelf", rt, V(sx * 5.1f, 0, 6.65f), 180);
            Inst("Desk", rt, V(sx * 4.8f, 0, -5.8f), 0);
            Inst("Carving_English", rt, V(sx * 5.1f, 1.6f, -6.95f), 0, V(1.0f, 1.0f, 1.0f));
        }
    }

    // ================================================================= SURFACE
    static void BuildSurface(Transform l0)
    {
        float th = 225f; Vector3 dir = Dir(th);
        StairFlight(l0, dir * (HUB_A + 1f + 12f) + V(0, 6, 0), th + 180f, 2, false);       // open-air stair rising to the surface
        var s = Empty(l0, "Surface", dir * 33f + V(0, 6, 0), th);                            // local +Z = away from the hub
        var room = MakeRoom(s, "SURFACE", "Surface Entrance", RoomKind.Surface, SubjectArea.None, 1, V(20f, 8f, 20f), V(0, 4f, 0));
        Piece(s, "Ground", "Box", "grass", V(0, -8f, 0), V(20f, 8f, 20f));
        Piece(s, "RockRim", "Box", "rock", V(0, -0.4f, -10f), V(20f, 0.4f, 0.8f), col: false);
        Inst("Archway", s, V(0, 0, -8f), 0, V(1.3f, 1.2f, 1.3f));
        Inst("Pillar", s, V(-4.6f, 0, -8f)); Inst("Pillar", s, V(4.6f, 0, -8f), 0, V(1f, 0.6f, 1f));
        Piece(s, "RuinWallL", "Box", "stoneDark", V(-7f, 0, -8f), V(4f, 1.8f, 1f)); Piece(s, "RuinWallR", "Box", "stoneDark", V(7.5f, 0, -8f), V(3f, 1.1f, 1f));
        Inst("Statue", s, V(-6f, 0, -4f), 140);
        var rnd = new System.Random(7);
        for (int i = 0; i < 9; i++)
        {
            float x = (float)(rnd.NextDouble() * 18 - 9), z = (float)(rnd.NextDouble() * 12 - 2);
            if (Mathf.Abs(x) < 4f && z < 3f) continue;
            float hgt = 2.2f + (float)rnd.NextDouble();
            Piece(s, "TrunkTree" + i, "Box", "wood", V(x, 0, z), V(0.5f, hgt, 0.5f));
            Piece(s, "Foliage" + i + "a", "Cone", "foliage", V(x, hgt * 0.5f, z), V(3.0f, hgt * 1.2f, 3.0f), col: false);
            Piece(s, "Foliage" + i + "b", "Cone", "foliage", V(x, hgt * 0.9f, z), V(2.2f, hgt * 0.9f, 2.2f), col: false);
        }
        for (int i = 0; i < 5; i++)
            Piece(s, "Rock" + i, "Ico", "rock", V((float)(rnd.NextDouble() * 18 - 9), 0.3f, (float)(rnd.NextDouble() * 14 - 2)), V(1.2f, 0.8f, 1.0f), Y(i * 40f), false);
        Spawn(s, "SurfaceSpawn", V(0, 0, -3.5f), 180f, SpawnKind.Player, 1);
        Connect(connRoot, "SURFACE__SYN", room, hubRoom, ConnectionKind.OpenArch, Dir(th) * (HUB_A + 0.5f), -dir, SubjectArea.None, MountOf(hubDoors[5]));
    }

    // ================================================================= STAGE 5: DUNGEONS (Level -1)
    static void BuildDungeons(Transform l1)
    {
        l1.position = V(150f, -40f, 0f);
        var defs = new List<System.Action<Transform, int>>();
        float x = 0;
        string[] names = { "DUN_PUZZLE_A", "DUN_OBSTACLE_A", "DUN_COMBAT_A", "DUN_MIXED_A" };
        for (int i = 0; i < 4; i++)
        {
            List<Node> nodes; List<Lk> extra = new List<Lk>();
            switch (i)
            {
                case 0:
                    nodes = TreeLayout(names[i], new object[] { "Entrance", 12f, -1, 0 }, new object[] { "Puzzle0", 12f, 0, 0 }, new object[] { "Puzzle1", 14f, 1, 1 },
                        new object[] { "Puzzle2", 12f, 2, 0 }, new object[] { "Puzzle3", 12f, 3, 3 }, new object[] { "Final", 14f, 4, 0 },
                        new object[] { "Side", 8f, 1, 3 }, new object[] { "Side", 8f, 3, 1 });
                    break;
                case 1:
                    nodes = TreeLayout(names[i], new object[] { "Entrance", 12f, -1, 0 }, new object[] { "PitA", 16f, 0, 0 }, new object[] { "PitB", 16f, 1, 0 },
                        new object[] { "PitC", 16f, 2, 0 }, new object[] { "Final", 14f, 3, 0 }, new object[] { "Side", 8f, 1, 3 });
                    break;
                case 2:
                    nodes = TreeLayout(names[i], new object[] { "Entrance", 12f, -1, 0 }, new object[] { "Combat", 16f, 0, 0 }, new object[] { "Combat", 16f, 1, 0 },
                        new object[] { "Elite", 20f, 2, 0 }, new object[] { "Final", 12f, 3, 0 }, new object[] { "Flank", 10f, 1, 3 }, new object[] { "Flank", 10f, 2, 3 });
                    foreach (int k in new[] { 1, 2, 3 }) nodes[k].h = k == 3 ? 9f : 7f;
                    extra.Add(new Lk { a = 5, b = 6 });
                    break;
                default:
                    nodes = TreeLayout(names[i], new object[] { "Entrance", 12f, -1, 0 }, new object[] { "Puzzle0", 12f, 0, 0 }, new object[] { "PitB", 16f, 1, 0 },
                        new object[] { "Combat", 16f, 2, 0 }, new object[] { "Question", 12f, 3, 1 }, new object[] { "Final", 14f, 4, 0 });
                    nodes[3].h = 7f;
                    break;
            }
            var root = Empty(l1, names[i], Vector3.zero, 0);
            float minX = 1e9f, maxX = -1e9f, minZ = 1e9f, maxZ = -1e9f;
            foreach (var n in nodes) { minX = Mathf.Min(minX, n.pos.x - n.size / 2); maxX = Mathf.Max(maxX, n.pos.x + n.size / 2); minZ = Mathf.Min(minZ, n.pos.z - n.size / 2); maxZ = Mathf.Max(maxZ, n.pos.z + n.size / 2); }
            MakeRoom(root, names[i], names[i].Replace("DUN_", "Dungeon ").Replace("_", " "), RoomKind.DungeonChamber, SubjectArea.None, -1,
                     V(maxX - minX, 9f, maxZ - minZ), V((minX + maxX) / 2f, 4.5f, (minZ + maxZ) / 2f));
            var links = TreeLinks(nodes); links.AddRange(extra);
            BuildGraph(root, root, nodes, links);
            for (int k = 0; k < nodes.Count; k++) DressCell(nodes[k], root, names[i], k, i == 0 && k == 0);
            // save as reusable prefab (instance stays connected in the scene), then lay the instances out side by side
            PrefabUtility.SaveAsPrefabAssetAndConnect(root.gameObject, Root + "/Prefabs/Dungeons/" + names[i] + ".prefab", InteractionMode.AutomatedAction);
            root.localPosition = V(x, 0, 0);
            x += 90f;
        }
    }

    static void QuestionStation(Transform rt, Vector3 pos)
    {
        Inst("Pedestal", rt, pos);
        Piece(rt, "QuestionCrystal", "Crystal", "glowNeutral", pos + V(0, 1.15f, 0), V(0.4f, 0.7f, 0.4f), col: false);
        Interact(rt, "QuestionStation", pos + V(0, 0, 1.0f), InteractionKind.QuestionStation);
    }

    static void RewardChest(Transform rt, Vector3 pos)
    {
        Piece(rt, "ChestBase", "Box", "wood", pos, V(1.4f, 0.7f, 0.9f));
        Piece(rt, "ChestLid", "Box", "woodDark", pos + V(0, 0.7f, 0), V(1.4f, 0.35f, 0.9f), col: false);
        Piece(rt, "ChestBand", "Box", "gold", pos + V(0, 0, 0.46f), V(0.25f, 0.9f, 0.03f), col: false);
        Interact(rt, "RewardChest", pos + V(0, 0, 1.2f), InteractionKind.Reward);
        Lamp(rt, pos + V(0, 1.5f, 0), HexC("#ffd27a"), 1.6f, 7f);
    }

    static void Platform(Transform rt, string name, Vector3 pos, float sz, string type)
    {
        string mat = type == "collapse" ? "unstable" : "stoneLight";
        var go = Piece(rt, name, "Box", mat, pos + V(0, -0.5f, 0), V(sz, 0.5f, sz));
        if (type == "move") { var mv = go.AddComponent<LayoutMover>(); mv.localOffset = V(0, 0, 7f); mv.speed = 0.3f; go.AddComponent<LayoutInteraction>().kind = InteractionKind.MovingPlatform; }
        if (type == "collapse") go.AddComponent<LayoutInteraction>().kind = InteractionKind.CollapsingPlatform;
    }

    static void DressCell(Node n, Transform dungeonRoot, string did, int index, bool first)
    {
        var rt = n.room.transform; float s = n.size, half = s / 2f, h = n.h;
        Lamp(rt, V(0, h - 1.2f, 0), HexC("#9ad8ff"), 2.2f, s * 1.3f);
        if (n.pit)
        {
            foreach (var kv in n.ops)   // landing ledges at every opening
            {
                bool ns = kv.Key % 2 == 0;
                Piece(rt, "Ledge" + kv.Key, "Box", "floor", Dir(kv.Key * 90f) * (half - 1.5f) + V(0, -0.5f, 0), V(ns ? s : 3f, 0.5f, ns ? 3f : (kv.Key == 3 ? 4f : s)));
            }
            if (n.kind == "PitA")
            {
                Platform(rt, "FerryPlatform", V(0, 0, -3.5f), 2.8f, "move");
                Platform(rt, "Stone", V(-5.5f, 0, -3.2f), 2.6f, "static");
            }
            else if (n.kind == "PitB")
                foreach (float z in new[] { -3.6f, -0.2f, 3.2f }) Platform(rt, "CollapsingPlatform", V(0, 0, z), 2.6f, "collapse");
            else
            {
                foreach (float z in new[] { -3.4f, -0.4f, 2.6f }) Piece(rt, "BridgeSegment", "Box", "stone", V(0, -0.4f, z), V(2.2f, 0.4f, 2.4f));
                Piece(rt, "Column1", "Box", "stoneDark", V(5.5f, -6f, -1.5f), V(1.6f, 6.75f, 1.6f));
                Piece(rt, "Column2", "Box", "stoneDark", V(5.5f, -6f, 1.8f), V(1.6f, 7.5f, 1.6f));
                Piece(rt, "RewardLedge", "Box", "stoneLight", V(5.5f, 1.0f, 4.4f), V(2.6f, 0.5f, 2.6f));
                Interact(rt, "Collectible", V(5.5f, 1.5f, 4.4f), InteractionKind.Collectible);
                Piece(rt, "ElevatedCrystal", "Crystal", "glowNeutral", V(5.5f, 1.5f, 4.4f), V(0.35f, 0.6f, 0.35f), col: false);
            }
            Interact(rt, "PressurePlate", V(0, 0, half - 2.5f), InteractionKind.PressurePlate);
            Piece(rt, "PressurePlateVisual", "Box", "gold", V(0, 0, half - 2.5f), V(1.4f, 0.05f, 1.4f), col: false);
            return;
        }
        switch (n.kind)
        {
            case "Entrance":
                for (int i = 0; i < 4; i++) Spawn(rt, "PlayerSpawn" + i, V(-3f + 2f * i, 0, -half + 3f), 0, SpawnKind.Player, (first && i == 0) ? 9 : 0);
                var portal = Inst("DungeonPortal", rt, V(0, 0, -half + 0.5f), 0);
                SetMat(portal, "SubjectGlow", "glowNeutral");
                Spawn(rt, "DungeonReturnPoint", V(0, 0, -half + 2.2f), 0, SpawnKind.DungeonReturn);
                Connect(dungeonRoot, did + "_RETURN_ENTRANCE", n.room, null, ConnectionKind.DungeonReturn, portal.transform.position + portal.transform.forward * 1.5f, -portal.transform.forward);
                Inst("Banner", rt, V(-4.5f, 2.0f, half - 0.4f), 180); Inst("Banner", rt, V(4.5f, 2.0f, half - 0.4f), 180);
                QuestionStation(rt, V(0, 0, 1.5f));   // introductory challenge
                break;
            case "Puzzle0": case "Puzzle1": case "Puzzle2": case "Puzzle3":
                int v = (index + n.kind.Length) % 3;
                if (v == 0) { for (int i = -1; i <= 1; i++) { Piece(rt, "SwitchBase" + i, "Box", "stoneDark", V(i * 3f, 0, 0), V(0.6f, 0.7f, 0.6f)); Piece(rt, "Lever", "Box", "iron", V(i * 3f, 0.7f, 0), V(0.1f, 0.6f, 0.1f), V(0, 0, 20 * i), false); Interact(rt, "PuzzleSwitch" + i, V(i * 3f, 0, 0.8f), InteractionKind.PuzzleSwitch); } }
                else if (v == 1) { for (int i = 0; i < 3; i++) { Piece(rt, "MovableBlock" + i, "Box", "stoneLight", V(-3f + i * 2.5f, 0, -1.5f), V(1.2f, 1.2f, 1.2f)); Interact(rt, "MovableBlock" + i, V(-3f + i * 2.5f, 0, -1.5f), InteractionKind.MovablePuzzleBlock); } for (int i = 0; i < 2; i++) { Piece(rt, "PressurePlate" + i, "Box", "gold", V(-2f + i * 4f, 0, 2.2f), V(1.6f, 0.06f, 1.6f), col: false); Interact(rt, "PressurePlate" + i, V(-2f + i * 4f, 0, 2.2f), InteractionKind.PressurePlate); } }
                else { for (int i = 0; i < 4; i++) { Inst("StoneTablet", rt, V(-3.6f + i * 2.4f, 0, 2.5f), 180); Piece(rt, "SequenceGlow" + i, "Box", i % 2 == 0 ? "glowScience" : "glowHistory", V(-3.6f + i * 2.4f, 0, 1.6f), V(0.5f, 0.03f, 0.5f), col: false); } var dev = Piece(rt, "RotatingDevice", "Oct", "gold", V(0, 1.0f, -1.5f), V(1.8f, 0.2f, 1.8f), col: false); dev.AddComponent<LayoutSpinner>().degreesPerSecond = 25f; }
                QuestionStation(rt, V(-half + 2f, 0, half - 2f));
                Piece(rt, "PuzzleGate", "Box", "iron", V(0, 0, half + 0.5f), V(5f, 5.2f, 0.4f));   // blocks the way forward until solved
                break;
            case "Side": case "Flank":
                Inst("Pedestal", rt, V(0, 0, 0)); Piece(rt, "Relic", "Crystal", "glowNeutral", V(0, 1.15f, 0), V(0.4f, 0.7f, 0.4f), col: false);
                Interact(rt, "Collectible", V(0, 0, 0.9f), InteractionKind.Collectible);
                Inst("MossPatch", rt, V(2f, 0, 2f)); Inst("CrystalCluster", rt, V(-half + 1.0f, 0, half - 1.0f));
                if (n.kind == "Flank" && index == 5) QuestionStation(rt, V(half - 2f, 0, -half + 2f));
                break;
            case "Combat": case "Elite":
                float q = s * 0.27f;
                foreach (int sx in new[] { -1, 1 }) foreach (int sz in new[] { -1, 1 }) Inst("Pillar", rt, V(sx * q, 0, sz * q), 0, V(1f, h / H, 1f));
                foreach (int sx in new[] { -1, 1 }) Piece(rt, "Cover", "Box", "stoneDark", V(sx * q * 1.9f, 0, 0), V(0.6f, 1.2f, 3f));
                Piece(rt, "ArenaRing", "Oct", "floorLight", V(0, 0.01f, 0), V(s * 0.7f, 0.03f, s * 0.7f), Y(0), false);
                if (n.kind == "Combat") { for (int i = 0; i < 3; i++) Spawn(rt, "EnemySpawn" + i, V(-3f + 3f * i, 0, half - 3f), 180, SpawnKind.Enemy); }
                else { Spawn(rt, "EliteSpawn", V(0, 0, 3f), 180, SpawnKind.EliteEnemy); Interact(rt, "GuardianArenaCenter", V(0, 0, 0), InteractionKind.GuardianArenaCenter); Piece(rt, "ArenaGlow", "Oct", "hazard", V(0, 0.04f, 0), V(s * 0.45f, 0.02f, s * 0.45f), Y(22.5f), false); }
                Spawn(rt, "PlayerRegroup", V(0, 0, -half + 2f), 0, SpawnKind.Player);
                break;
            case "Question":
                QuestionStation(rt, V(0, 0, 0)); Inst("Statue", rt, V(-3.5f, 0, 3f), 150); Inst("Statue", rt, V(3.5f, 0, 3f), 210);
                Spawn(rt, "PlayerRegroup", V(0, 0, -half + 2f), 0, SpawnKind.Player);
                break;
            case "Final":
                RewardChest(rt, V(0, 0, 1.0f));
                Interact(rt, "FinalObjective", V(0, 0, -2f), InteractionKind.Objective);
                var ex = Inst("DungeonPortal", rt, V(0, 0, half - 0.5f), 180);
                SetMat(ex, "SubjectGlow", "glowNeutral");
                Spawn(rt, "DungeonExitPoint", V(0, 0, half - 2.2f), 180, SpawnKind.DungeonReturn);
                Connect(dungeonRoot, did + "_EXIT", n.room, null, ConnectionKind.DungeonReturn, ex.transform.position + ex.transform.forward * 1.5f, -ex.transform.forward);
                break;
        }
        Scatter(rt, s, h, n.id.GetHashCode(), 4, LightPool, 15);
    }

    // ================================================================= STAGE 6: FORGOTTEN ARCHIVES (Level -2)
    static void BuildForgotten(Transform l2)
    {
        Vector3 d1 = Dir(45f);
        StairFlight(l2, d1 * (HUB_A + 1f), 45f, 4, true);                                        // Synthesis sealed door -> down 12 m
        var f = Empty(l2, "ForgottenFrame", d1 * (HUB_A + 1f + 24f) + V(0, -12f, 0), 45f);     // local +Z = deeper NE
        var nodes = new List<Node>
        {
            new Node { id = "FORGOTTEN_CENTER", kind = "FCenter", size = 18f, h = 8f, pos = V(0, 0, 10f), rk = RoomKind.ForgottenArchive, level = -2 },
            new Node { id = "FORGOTTEN_WEST", kind = "FColl", size = 10f, h = 6.5f, pos = V(-20f, 0, 10f), rk = RoomKind.ForgottenArchive, level = -2 },
            new Node { id = "FORGOTTEN_EAST", kind = "FColl", size = 10f, h = 6.5f, pos = V(20f, 0, 10f), rk = RoomKind.ForgottenArchive, level = -2 },
            new Node { id = "FORGOTTEN_NW", kind = "FColl", size = 10f, h = 6.5f, pos = V(-20f, 0, 26f), rk = RoomKind.ForgottenArchive, level = -2 },
            new Node { id = "FORGOTTEN_NE", kind = "FColl", size = 10f, h = 6.5f, pos = V(20f, 0, 26f), rk = RoomKind.ForgottenArchive, level = -2 },
        };
        nodes[0].ops[2] = "Door_OpenArch"; nodes[0].ops[0] = "Door_SealedStair";
        var links = new List<Lk>
        {
            new Lk { a = 0, b = 1, oa = "Door_Knowledge" }, new Lk { a = 0, b = 2, oa = "Door_KeyLocked" },
            new Lk { a = 1, b = 3, oa = "Door_Knowledge" }, new Lk { a = 2, b = 4, oa = "Door_Knowledge" },
        };
        BuildGraph(f, connRoot, nodes, links);
        TintDoor(nodes[0].doors[3], SubjectArea.Science); TintDoor(nodes[1].doors[0], SubjectArea.History); TintDoor(nodes[2].doors[0], SubjectArea.English);
        TintDoor(nodes[0].doors[0], SubjectArea.None);
        Connect(connRoot, "SYN__FORGOTTEN_CENTER", hubRoom, nodes[0].room, ConnectionKind.SealedStairwell, d1 * (HUB_A + 0.5f), d1, SubjectArea.None, MountOf(hubDoors[1]));
        Spawn(nodes[0].room.transform, "PlayerSpawn", V(0, 0, -5f), 0, SpawnKind.Player, 7);

        int ti = 0;
        foreach (var n in nodes)
        {
            var rt = n.room.transform; float half = n.size / 2f;
            Lamp(rt, V(0, n.h - 1.5f, 0), n.kind == "FCenter" ? HexC("#7fb8ff") : HexC("#8fffd0"), 2.0f, n.size * 1.4f);
            Piece(rt, "AgedFloorPatch", "Box", "mossDark", V(0, 0.01f, 0), V(n.size * 0.5f, 0.02f, n.size * 0.4f), Y(12), false);
            if (n.kind == "FCenter")
            {
                Piece(rt, "CenterDais", "Oct", "stoneLight", V(0, 0, 0), V(7f, 0.2f, 7f));
                Piece(rt, "CenterGlow", "Oct", "crystal", V(0, 0.2f, 0), V(4f, 0.03f, 4f), Y(22.5f), false);
                Inst("Desk", rt, V(0, 0.2f, 0));
                Interact(rt, "CentralArchiveTable", V(0, 0.2f, 1.2f), InteractionKind.SubjectStation);
                foreach (int sx in new[] { -1, 1 })
                {
                    Inst("Bookshelf", rt, V(sx * 5.5f, 0, 8.3f), 180); Inst("Bookshelf", rt, V(sx * 5.5f, 0, -8.3f), 0);
                    Inst("BookshelfDamaged", rt, V(sx * 8.3f, 0, 5.5f), -sx * 90); Inst("BookshelfDamaged", rt, V(sx * 8.3f, 0, -5.5f), -sx * 90);
                    Inst("StoneTablet", rt, V(sx * 3.0f, 0, -5.0f), 0); Interact(rt, "AncientTablet" + (ti++), V(sx * 3.0f, 0, -4.0f), InteractionKind.Collectible);
                }
                Interact(rt, "ChallengeStation", V(0, 0, 5.5f), InteractionKind.QuestionStation);
                Piece(rt, "StairwellMark", "Box", "crystal", V(0, 0.01f, half - 2f), V(1.2f, 0.03f, 3.2f), col: false);
            }
            else
            {
                Inst("Bookshelf", rt, V(-2.5f, 0, half - 0.7f), 180); Inst("BookshelfDamaged", rt, V(2.5f, 0, half - 0.7f), 180);
                QuestionStation(rt, V(0, 0, 0)); Inst("StoneTablet", rt, V(0, 0, -half + 1.2f), 0);
                Interact(rt, "AncientTablet" + (ti++), V(0, 0, -half + 2.2f), InteractionKind.Collectible);
                Interact(rt, "ChallengePuzzle", V(2.5f, 0, -1.5f), InteractionKind.PuzzleSwitch);
            }
            Scatter(rt, n.size, n.h, n.id.GetHashCode(), n.kind == "FCenter" ? 12 : 8, AgedPool, 15);
        }
    }

    // ================================================================= STAGE 7: CUSTODIANS' VAULT (Level -3)
    static void BuildVault(Transform l3)
    {
        Transform ff = GameObject.Find("ForgottenFrame").transform;
        StairFlight(l3, ff.TransformPoint(V(0, 0, 20f)), 45f, 4, true);                        // central stair: Forgotten Archives -> Vault
        var v = Empty(l3, "VaultFrame", ff.TransformPoint(V(0, -12f, 44f)), 45f);
        var nodes = new List<Node>
        {
            new Node { id = "VAULT_CENTER", kind = "VCenter", size = 24f, h = 10f, pos = V(0, 0, 13f), rk = RoomKind.VaultChamber, level = -3 },
            new Node { id = "VAULT_TRIAL_MATH", kind = "VTrial", size = 12f, h = 8f, pos = V(-24f, 0, 13f), rk = RoomKind.VaultChamber, level = -3, subj = SubjectArea.Mathematics },
            new Node { id = "VAULT_TRIAL_SCI", kind = "VTrial", size = 12f, h = 8f, pos = V(24f, 0, 13f), rk = RoomKind.VaultChamber, level = -3, subj = SubjectArea.Science },
            new Node { id = "VAULT_TRIAL_HIST", kind = "VTrial", size = 12f, h = 8f, pos = V(-24f, 0, 31f), rk = RoomKind.VaultChamber, level = -3, subj = SubjectArea.History },
            new Node { id = "VAULT_TRIAL_ENG", kind = "VTrial", size = 12f, h = 8f, pos = V(24f, 0, 31f), rk = RoomKind.VaultChamber, level = -3, subj = SubjectArea.English },
            new Node { id = "VAULT_GUARDIAN_ARENA", kind = "VArena", size = 24f, h = 12f, pos = V(0, 0, 43f), rk = RoomKind.VaultChamber, level = -3 },
        };
        nodes[0].ops[2] = "Door_OpenArch";
        var links = new List<Lk>
        {
            new Lk { a = 0, b = 1, oa = "Door_Knowledge" }, new Lk { a = 0, b = 2, oa = "Door_Knowledge" },
            new Lk { a = 1, b = 3, oa = "Door_Knowledge" }, new Lk { a = 2, b = 4, oa = "Door_Knowledge" },
            new Lk { a = 0, b = 5, oa = "Door_KeyAndKnowledge" },
        };
        BuildGraph(v, connRoot, nodes, links);
        TintDoor(nodes[0].doors[3], SubjectArea.Mathematics); TintDoor(nodes[0].doors[1], SubjectArea.Science);
        TintDoor(nodes[1].doors[0], SubjectArea.History); TintDoor(nodes[2].doors[0], SubjectArea.English);
        TintDoor(nodes[0].doors[0], SubjectArea.None);
        var fc = Rooms.Find(r => r.roomId == "FORGOTTEN_CENTER");
        Connect(connRoot, "FORGOTTEN_CENTER__VAULT_CENTER", fc, nodes[0].room, ConnectionKind.SealedStairwell, ff.TransformPoint(V(0, 0, 19.5f)), ff.TransformDirection(Vector3.forward), SubjectArea.None, MountOf(GameObject.Find("FORGOTTEN_CENTER").GetComponent<LayoutRoom>() != null ? FindDoorByDir(fc, 0) : null));

        foreach (var n in nodes)
        {
            var rt = n.room.transform; float half = n.size / 2f;
            Lamp(rt, V(0, n.h - 1.5f, 0), n.subj == SubjectArea.None ? HexC("#8fb8ff") : SubjColor(n.subj), 2.4f, n.size * 1.5f);
            if (n.kind == "VCenter")
            {
                float[] ro = { 22f, 17f, 12f, 7f }; string[] rm = { "stoneDark", "gold", "stoneLight", "stoneDark" };
                for (int i = 0; i < 4; i++) Piece(rt, "FloorRing" + i, "Oct", rm[i], V(0, 0.02f * i, 0), V(ro[i], 0.02f, ro[i]), col: false);
                for (int k = 0; k < 8; k++) Piece(rt, "FloorSpoke" + k, "Box", k % 2 == 0 ? "crystal" : "gold", Dir(k * 45f) * 5.5f + V(0, 0.08f, 0), V(0.35f, 0.02f, 4.5f), Y(k * 45f), false);
                Piece(rt, "CorePlinth", "Oct", "stoneDark", V(0, 0, 0), V(5.5f, 0.6f, 5.5f));
                Piece(rt, "CoreStem", "Oct", "stone", V(0, 0.6f, 0), V(2.2f, 1.2f, 2.2f));
                var core = Piece(rt, "SynthesisCore", "Ico", "crystal", V(0, 3.6f, 0), V(2.6f, 2.6f, 2.6f), col: false);
                core.AddComponent<LayoutSpinner>().degreesPerSecond = 15f;
                Interact(rt, "SynthesisCore_Interact", V(0, 0.6f, 2.8f), InteractionKind.SynthesisCore);
                for (int k = 0; k < 6; k++) { var sh = Empty(rt, "ShardOrbit" + k, V(0, 3.6f, 0), k * 60f); sh.gameObject.AddComponent<LayoutSpinner>().degreesPerSecond = 22f; Piece(sh, "Shard", "Crystal", "crystal", V(2.4f, -0.4f, 0), V(0.35f, 0.9f, 0.35f), col: false); }
                Lamp(rt, V(0, 5f, 0), HexC("#7fe9ff"), 4f, 24f);
                for (int k = 0; k < 8; k++) Inst("Pillar", rt, Dir(22.5f + 45f * k) * 9.8f, 0, V(1.8f, 10f / H, 1.8f));      // monumental pillars
                foreach (int sx in new[] { -1, 1 })                                                                           // ancient mechanical structures
                {
                    Piece(rt, "GearWall", "Oct", "iron", V(sx * 11.3f, 5.5f, 4.5f), V(3.0f, 0.3f, 3.0f), V(0, 0, 90f), false).AddComponent<LayoutSpinner>().degreesPerSecond = 12f * sx;
                    Piece(rt, "GearWall2", "Oct", "gold", V(sx * 11.3f, 5.5f, -4.5f), V(1.8f, 0.3f, 1.8f), V(0, 0, 90f), false).AddComponent<LayoutSpinner>().degreesPerSecond = -20f * sx;
                }
                var lift = Empty(rt, "ReturnLift", V(0, 0, -7f), 0);
                Piece(lift, "Pad", "Oct", "gold", V(0, 0, 0), V(3.4f, 0.1f, 3.4f), col: false);
                Piece(lift, "PadGlow", "Oct", "stoneDark", V(0, 0.1f, 0), V(2.6f, 0.03f, 2.6f), Y(22.5f), false);
                Interact(lift, "ReturnLift_Interact", V(0, 0, 0), InteractionKind.ReturnLift);   // activate after the final objective
                Spawn(rt, "PlayerSpawn", V(0, 0, -9.5f), 0, SpawnKind.Player, 8);
                Spawn(rt, "PlayerSpawn2", V(3, 0, -9.5f), 0, SpawnKind.Player);
                Spawn(rt, "PlayerSpawn3", V(-3, 0, -9.5f), 0, SpawnKind.Player);
                Scatter(rt, n.size, n.h, 77, 8, new[] { "CrystalCluster", "MossPatch", "TabletBroken", "HangingRoots" }, 15);
            }
            else if (n.kind == "VTrial")
            {
                Piece(rt, "TrialRing", "Oct", GlowKey(n.subj), V(0, 0.01f, 0), V(5.5f, 0.03f, 5.5f), col: false);
                Piece(rt, "TrialRing2", "Oct", "stoneDark", V(0, 0.04f, 0), V(5f, 0.03f, 5f), Y(22.5f), false);
                QuestionStation(rt, V(0, 0, 0));
                Interact(rt, "TrialChallenge", V(0, 0, 2.2f), InteractionKind.SubjectStation, n.subj);
                Inst("Carving_" + n.subj, rt, V(0, 1.2f, half - 0.05f), 180, V(1.4f, 1.4f, 1.4f));
                Inst("Pillar", rt, V(-4f, 0, -4f), 0, V(1f, 8f / H, 1f)); Inst("Pillar", rt, V(4f, 0, -4f), 0, V(1f, 8f / H, 1f));
                Inst("CrystalCluster", rt, V(-4.5f, 0, 4.5f)); Inst("CrystalCluster", rt, V(4.5f, 0, 4.5f));
            }
            else   // guardian arena
            {
                Piece(rt, "ArenaBoundary", "Oct", "gold", V(0, 0.01f, 0), V(21f, 0.03f, 21f), Y(0), false);
                Piece(rt, "ArenaFloor", "Oct", "pit", V(0, 0.04f, 0), V(20.4f, 0.03f, 20.4f), Y(0), false);
                Piece(rt, "ArenaGlow", "Oct", "hazard", V(0, 0.07f, 0), V(9f, 0.02f, 9f), Y(22.5f), false);
                Interact(rt, "GuardianArenaCenter", V(0, 0, 0), InteractionKind.GuardianArenaCenter);
                Spawn(rt, "GuardianSpawn", V(0, 0, 4f), 180, SpawnKind.Guardian);
                for (int i = 0; i < 4; i++) Spawn(rt, "PlayerSpawn" + i, V(-3f + 2f * i, 0, -half + 2.5f), 0, SpawnKind.Player);
                foreach (int sx in new[] { -1, 1 }) foreach (int sz in new[] { -1, 1 }) Inst("Pillar", rt, V(sx * 9f, 0, sz * 9f), 0, V(1.6f, 12f / H, 1.6f));
                for (int k = 0; k < 4; k++) Piece(rt, "Cover", "Box", "stoneDark", Dir(k * 90f + 45f) * 5.5f, V(2.4f, 1.3f, 0.7f), Y(k * 90f + 45f));
                Interact(rt, "GuardianDefeatedObjective", V(0, 0, half - 3f), InteractionKind.Objective);
            }
        }
    }

    static GameObject FindDoorByDir(LayoutRoom room, int dir)
    {
        var w = room.transform.Find("Wall_" + dir);
        if (w == null) return null;
        foreach (var m in w.GetComponentsInChildren<LayoutDoorMount>()) return m.gameObject;
        return null;
    }

    // ================================================================= STAGE 8: LIGHTING / ATMOSPHERE
    static void BuildLighting()
    {
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
        RenderSettings.ambientLight = HexC("#2b3045");
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.ExponentialSquared;
        RenderSettings.fogColor = HexC("#10121a");
        RenderSettings.fogDensity = 0.011f;
        if (GameObject.Find("SurfaceSun") == null)
        {
            var sun = new GameObject("SurfaceSun"); sun.transform.SetParent(sceneRoot, false);
            sun.transform.rotation = Quaternion.Euler(50, -30, 0);
            var l = sun.AddComponent<Light>(); l.type = LightType.Directional; l.intensity = 0.9f; l.color = HexC("#fff1d6"); l.shadows = LightShadows.Soft;
        }
    }

    static void SpawnTestPlayer()
    {
        var p = new GameObject("TestPlayer (delete later)");
        p.transform.SetParent(sceneRoot, false);
        var cc = p.AddComponent<CharacterController>(); cc.height = 1.8f; cc.radius = 0.4f; cc.center = V(0, 0.9f, 0); cc.stepOffset = 0.55f;
        var cam = new GameObject("Camera"); cam.transform.SetParent(p.transform, false); cam.transform.localPosition = V(0, 1.6f, 0);
        cam.AddComponent<Camera>().nearClipPlane = 0.05f; cam.AddComponent<AudioListener>(); cam.tag = "MainCamera";
        p.AddComponent<LayoutDebugWalker>().cam = cam.transform;
        foreach (var s in Object.FindObjectsByType<LayoutSpawn>(FindObjectsSortMode.None))
            if (s.debugHotkey == 1) { p.transform.position = s.transform.position; p.transform.rotation = Quaternion.Euler(0, s.transform.eulerAngles.y, 0); }
    }

    static void MarkStatic(Transform root)
    {
        var flags = StaticEditorFlags.BatchingStatic | StaticEditorFlags.OccluderStatic | StaticEditorFlags.OccludeeStatic;
        foreach (var t in root.GetComponentsInChildren<Transform>(true))
        {
            if (t.GetComponent<MeshRenderer>() == null) continue;
            if (t.GetComponentInParent<LayoutSpinner>() != null || t.GetComponentInParent<LayoutMover>() != null) continue;
            GameObjectUtility.SetStaticEditorFlags(t.gameObject, flags);
        }
    }

    // ================================================================= DOCUMENTATION OUTPUT
    static void WriteSceneMap()
    {
        var sb = new StringBuilder();
        sb.AppendLine("THE ARCHIVES BENEATH - generated scene map");
        sb.AppendLine("Units: metres. Level 0 y=0 | Level -2 y=-12 | Level -3 y=-24 | Level -1 dungeons at (150+, -40, 0), 90 m apart.");
        sb.AppendLine("Hotkeys in play mode: 1 Surface, 2 Synthesis, 3 Math, 4 Science, 5 History, 6 English, 7 Forgotten Archives, 8 Vault, 9 Puzzle dungeon.");
        sb.AppendLine().AppendLine("== ROOMS (" + Rooms.Count + ") ==");
        foreach (var r in Rooms) sb.AppendLine(string.Format("{0,-34} {1,-18} L{2,-3} {3,-12} {4}", r.roomId, r.kind, r.level, r.subject, r.transform.TransformPoint(r.localCenter).ToString("F1")));
        sb.AppendLine().AppendLine("== CONNECTIONS (" + Conns.Count + ") ==");
        foreach (var c in Conns) sb.AppendLine(string.Format("{0,-46} {1,-20} {2} -> {3} {4}", c.connectionId, c.kind, c.roomA ? c.roomA.roomId : "(none)", c.roomB ? c.roomB.roomId : "(runtime: DungeonManager)", c.subject != SubjectArea.None ? "[" + c.subject + "]" : ""));
        sb.AppendLine().AppendLine("== PREFABS (" + P.Count + ") in " + Root + "/Prefabs ==");
        foreach (var k in P.Keys) sb.AppendLine("  " + k);
        sb.AppendLine("  Dungeons/: DUN_PUZZLE_A, DUN_OBSTACLE_A, DUN_COMBAT_A, DUN_MIXED_A");
        File.WriteAllText(Root + "/SceneMap.txt", sb.ToString());
        AssetDatabase.Refresh();
    }
}
}
#endif
