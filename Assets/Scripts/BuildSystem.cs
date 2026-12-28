using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

// Put this on Car Model.
// Z wall, X floor, C stairs, V cone (same key again = put away). Hold LEFT MOUSE to build.
// G = edit mode (click or drag over tiles, R rotates stairs). F = delete piece under mouse.
public class BuildSystem : MonoBehaviour
{
    public float cell = 8f;
    public float height = 4f;
    public float thickness = 0.3f;
    public float lifetime = 5f;   // seconds before a build disappears
    public float popTime = 0.12f; // build-in animation
    public float buildDelay = 0.15f; // minimum time between two builds
    public int maxPieces = 30;       // oldest one goes when you pass this

    const int Wall = 1, Floor = 2, Stairs = 3, Cone = 4;
    const int IgnoreRaycastLayer = 2; // the car's rays skip this layer

    class Piece
    {
        public int type;
        public Vector3 spot;   // where it sits, used to block doubles
        public float born, expires;
        public GameObject root;
        public readonly List<Tile> tiles = new List<Tile>();
    }

    class Tile
    {
        public Piece piece;
        public GameObject go;
        public MeshCollider col;
        public Transform visual;
        public Renderer rend;
        public bool removed;
    }

    private readonly string[] names = { "", "Wall", "Floor", "Stairs", "Cone" };
    private readonly KeyCode[] keys = { KeyCode.Z, KeyCode.X, KeyCode.C, KeyCode.V };
    private readonly Mesh[][] meshes = new Mesh[5][];          // made once, shared forever
    private readonly Stack<Piece>[] pool = new Stack<Piece>[5]; // old pieces get reused
    private readonly Piece[] ghosts = new Piece[5];            // one preview per type
    private readonly List<Piece> active = new List<Piece>();
    private readonly Dictionary<Collider, Tile> lookup = new Dictionary<Collider, Tile>();
    private readonly RaycastHit[] hits = new RaycastHit[64];

    private Material solid, ghostMat, removedMat;
    private Camera cam;
    private Rigidbody rb;
    private int selected;
    private bool editing;
    private Tile lastToggled;
    private float nextBuild;
    private Vector3 dir = Vector3.forward;

    void Start()
    {
        rb = GetComponent<Rigidbody>();
        cam = Camera.main != null ? Camera.main : FindFirstObjectByType<Camera>();
        rb.maxDepenetrationVelocity = 5f; // building under the car pushes it up gently

        GameObject temp = GameObject.CreatePrimitive(PrimitiveType.Cube);
        solid = new Material(temp.GetComponent<Renderer>().sharedMaterial);
        solid.color = new Color(0.75f, 0.52f, 0.3f);
        solid.enableInstancing = true;
        temp.SetActive(false);
        Destroy(temp);

        ghostMat = new Material(Shader.Find("Sprites/Default"));
        ghostMat.color = new Color(0.2f, 0.6f, 1f, 0.35f);
        removedMat = new Material(Shader.Find("Sprites/Default"));
        removedMat.color = new Color(1f, 0.2f, 0.2f, 0.3f);

        for (int type = Wall; type <= Cone; type++)
        {
            meshes[type] = MakeMeshes(type);
            pool[type] = new Stack<Piece>();
            ghosts[type] = NewPiece(type, true);
        }
    }

    void Update()
    {
        for (int type = Wall; type <= Cone; type++)
        {
            if (!Input.GetKeyDown(keys[type - 1])) continue;
            if (editing) SetEditing(false);
            selected = selected == type ? 0 : type;
        }

        if (Input.GetKeyDown(KeyCode.G)) SetEditing(!editing);
        if (Input.GetKeyDown(KeyCode.F)) DeleteUnderMouse();
        if (editing) Edit();

        Preview();
        AgePieces();
    }

    // ---------- placing ----------

    void Preview()
    {
        for (int type = Wall; type <= Cone; type++)
            if (type != selected) ghosts[type].root.SetActive(false);
        if (selected == 0 || editing) return;

        // face the way the camera looks
        Vector3 f = cam.transform.forward;
        f.y = 0;
        f.Normalize();
        Vector3 wanted = Mathf.Abs(f.x) > Mathf.Abs(f.z)
            ? new Vector3(Mathf.Sign(f.x), 0, 0)
            : new Vector3(0, 0, Mathf.Sign(f.z));
        if (Vector3.Dot(f, wanted) > Vector3.Dot(f, dir) + 0.15f) dir = wanted;

        // the square you are aiming at (never more than 1.5 squares from the car)
        Vector3 p = transform.position;
        Vector3 offset = AimPoint() - p;
        offset.y = 0;
        Vector3 aim = p + Vector3.ClampMagnitude(offset, cell * 1.5f);
        Vector3 center = new Vector3(Mathf.Round(aim.x / cell) * cell, 0, Mathf.Round(aim.z / cell) * cell);

        Vector3 nearEdge = center - dir * (cell / 2f + 0.1f);
        center.y = Mathf.Round(GroundY(new Vector3(nearEdge.x, p.y + 4f, nearEdge.z), p.y - 1.7f) * 4f) / 4f;

        if (selected == Stairs) ConnectStairs(ref center);

        Vector3 spot = selected == Wall ? center - dir * (cell / 2f) : center;

        Piece ghost = ghosts[selected];
        bool free = !Occupied(selected, spot) && !AboveCar(selected, center)
            && Vector3.Dot(center - p, dir) < cell * 2.5f; // no endless tower
        if (free && Input.GetMouseButton(0) && Time.time >= nextBuild)
        {
            Place(selected, spot, center);
            nextBuild = Time.time + buildDelay;
            free = false;
        }
        ghost.root.SetActive(free);
        if (free) ghost.root.transform.SetPositionAndRotation(center, Quaternion.LookRotation(dir));
    }

    // continue the staircase: each new stair starts where the last one ends
    void ConnectStairs(ref Vector3 center)
    {
        Piece behind = StairAt(center - dir * cell);
        if (behind != null) center.y = behind.spot.y + height;

        for (int i = 0; i < 3; i++)
        {
            Piece here = StairAt(center);
            if (here == null) return;
            center = here.spot + dir * cell + Vector3.up * height;
        }
    }

    // highest stair in this square, facing the same way, that the car can reach
    Piece StairAt(Vector3 square)
    {
        Piece found = null;
        foreach (Piece piece in active)
        {
            if (piece.type != Stairs) continue;
            if (Mathf.Abs(piece.spot.x - square.x) > 0.5f || Mathf.Abs(piece.spot.z - square.z) > 0.5f) continue;
            if (Vector3.Dot(piece.root.transform.forward, dir) < 0.9f) continue;
            if (piece.spot.y > transform.position.y + height) continue;
            if (found == null || piece.spot.y > found.spot.y) found = piece;
        }
        return found;
    }

    // would this piece end up over the car?
    bool AboveCar(int type, Vector3 center)
    {
        CapsuleCollider capsule = GetComponent<CapsuleCollider>();
        Vector3 middle = transform.TransformPoint(capsule.center);
        float h = cell / 2f;
        Quaternion toPiece = Quaternion.Inverse(Quaternion.LookRotation(dir));

        for (int i = -1; i <= 1; i++) // back, middle, front of the car
        {
            Vector3 point = middle + transform.forward * (2.5f * i);
            Vector3 local = toPiece * (point - center);
            if (Mathf.Abs(local.x) > h || Mathf.Abs(local.z) > h) continue;

            float surface = center.y;
            if (type == Stairs) surface += (local.z + h) / cell * height;
            if (type == Cone) surface += height / 2f * (1f - Mathf.Max(Mathf.Abs(local.x), Mathf.Abs(local.z)) / h);
            if (surface - thickness > point.y + 0.3f) return true;
        }
        return false;
    }

    // what the crosshair (middle of the screen) is pointing at
    Vector3 AimPoint()
    {
        Ray ray = cam.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));
        int count = Physics.RaycastNonAlloc(ray, hits, 60f,
            Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
        float best = Mathf.Infinity;
        Vector3 point = ray.GetPoint(20f);
        for (int i = 0; i < count; i++)
        {
            if (hits[i].rigidbody == rb || hits[i].distance >= best) continue;
            best = hits[i].distance;
            point = hits[i].point;
        }
        return point;
    }

    bool Occupied(int type, Vector3 spot)
    {
        foreach (Piece piece in active)
        {
            if (piece.type != type) continue;
            Vector3 d = piece.spot - spot;
            if (Mathf.Abs(d.x) < 0.5f && Mathf.Abs(d.z) < 0.5f && Mathf.Abs(d.y) < height * 0.75f) return true;
        }
        return false;
    }

    void Place(int type, Vector3 spot, Vector3 center)
    {
        if (active.Count >= maxPieces) Remove(active[0]);
        Piece piece = pool[type].Count > 0 ? pool[type].Pop() : NewPiece(type, false);
        piece.spot = spot;
        piece.born = Time.time;
        piece.expires = Time.time + lifetime;
        piece.root.transform.SetPositionAndRotation(center, Quaternion.LookRotation(dir));
        foreach (Tile t in piece.tiles)
        {
            SetRemoved(t, false);
            t.visual.localScale = new Vector3(1f, 0.1f, 1f);
        }
        piece.root.SetActive(true);
        active.Add(piece);
        if (type != Wall) PushCarOnTop(piece);
    }

    // if a new build lands inside the car, lift the car on top of it
    void PushCarOnTop(Piece piece)
    {
        CapsuleCollider capsule = GetComponent<CapsuleCollider>();
        Vector3 middle = transform.TransformPoint(capsule.center);
        float radius = capsule.radius * transform.lossyScale.y;
        float bottom = middle.y - radius;
        float top = middle.y + radius;
        float highest = bottom;
        Physics.SyncTransforms(); // so the new piece can be hit right away

        for (int i = -1; i <= 1; i++) // back, middle, front of the car
        {
            Vector3 from = middle + transform.forward * (2.5f * i) + Vector3.up * 10f;
            foreach (Tile t in piece.tiles)
            {
                if (!t.col.Raycast(new Ray(from, Vector3.down), out RaycastHit hit, 20f)) continue;
                if (hit.point.y - thickness < top && hit.point.y > highest) highest = hit.point.y;
            }
        }

        if (highest > bottom + 0.2f)
            rb.position += Vector3.up * (highest - bottom + 0.1f);
    }

    void AgePieces()
    {
        for (int i = active.Count - 1; i >= 0; i--)
        {
            Piece piece = active[i];
            if (editing) piece.expires += Time.deltaTime; // timer pauses while editing

            float grow = Mathf.Clamp01((Time.time - piece.born) / popTime);
            Vector3 scale = new Vector3(1f, Mathf.Lerp(0.1f, 1f, grow), 1f);
            foreach (Tile t in piece.tiles) t.visual.localScale = scale;

            if (Time.time >= piece.expires) Remove(piece);
        }
    }

    void Remove(Piece piece)
    {
        piece.root.SetActive(false);
        active.Remove(piece);
        pool[piece.type].Push(piece);
    }

    float GroundY(Vector3 from, float fallback)
    {
        int count = Physics.RaycastNonAlloc(from, Vector3.down, hits, 20f,
            Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
        float best = Mathf.Infinity;
        float y = fallback;
        for (int i = 0; i < count; i++)
        {
            if (hits[i].rigidbody == rb || hits[i].distance >= best) continue;
            best = hits[i].distance;
            y = hits[i].point.y;
        }
        return y;
    }

    // ---------- editing ----------

    void SetEditing(bool on)
    {
        editing = on;
        lastToggled = null;
        if (on) selected = 0;
        foreach (Piece piece in active)
            foreach (Tile t in piece.tiles)
                if (t.removed) SetRemoved(t, true);
    }

    // removed tiles: red and drive-through while editing, fully gone after
    void SetRemoved(Tile t, bool removed)
    {
        t.removed = removed;
        t.col.isTrigger = removed;
        t.go.layer = removed ? IgnoreRaycastLayer : 0;
        t.col.enabled = !removed || editing;
        t.rend.enabled = !removed || editing;
        t.rend.sharedMaterial = removed ? removedMat : solid;
    }

    void Edit()
    {
        if (!Input.GetMouseButton(0)) lastToggled = null;
        else
        {
            Tile t = TileUnderMouse();
            if (t != null && t != lastToggled)
            {
                SetRemoved(t, !t.removed);
                lastToggled = t;
            }
        }

        if (Input.GetKeyDown(KeyCode.R))
        {
            Tile t = TileUnderMouse();
            if (t != null && t.piece.type == Stairs) t.piece.root.transform.Rotate(0f, 90f, 0f);
        }
    }

    Tile TileUnderMouse()
    {
        int count = Physics.RaycastNonAlloc(cam.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f)), hits, 100f,
            Physics.AllLayers, QueryTriggerInteraction.Collide);
        Tile found = null;
        float best = Mathf.Infinity;
        for (int i = 0; i < count; i++)
        {
            if (hits[i].distance >= best || !lookup.TryGetValue(hits[i].collider, out Tile t)) continue;
            best = hits[i].distance;
            found = t;
        }
        return found;
    }

    void DeleteUnderMouse()
    {
        Tile t = TileUnderMouse();
        if (t != null) Remove(t.piece);
    }

    // ---------- making pieces ----------

    Piece NewPiece(int type, bool isGhost)
    {
        Piece piece = new Piece { type = type, root = new GameObject(names[type]) };
        foreach (Mesh mesh in meshes[type])
        {
            GameObject go = new GameObject("Tile");
            go.transform.SetParent(piece.root.transform, false);
            GameObject vis = new GameObject("Visual");
            vis.transform.SetParent(go.transform, false);
            vis.AddComponent<MeshFilter>().sharedMesh = mesh;
            MeshRenderer r = vis.AddComponent<MeshRenderer>();
            r.sharedMaterial = isGhost ? ghostMat : solid;
            r.shadowCastingMode = ShadowCastingMode.Off;
            if (isGhost) continue; // previews have no collision

            MeshCollider col = go.AddComponent<MeshCollider>();
            col.convex = true;
            col.sharedMesh = mesh;
            Tile tile = new Tile { piece = piece, go = go, col = col, visual = vis.transform, rend = r };
            piece.tiles.Add(tile);
            lookup[col] = tile;
        }
        piece.root.SetActive(false);
        return piece;
    }

    Mesh[] MakeMeshes(int type)
    {
        var list = new List<Mesh>();
        float h = cell / 2f;
        Vector3 down = Vector3.down * thickness;

        if (type == Wall) // 9 tiles
        {
            float w = cell / 3f, t = height / 3f;
            for (int y = 0; y < 3; y++)
                for (int x = 0; x < 3; x++)
                {
                    float x0 = -h + x * w, y0 = y * t;
                    list.Add(Slab(Vector3.forward * thickness,
                        new Vector3(x0, y0, -h), new Vector3(x0 + w, y0, -h),
                        new Vector3(x0 + w, y0 + t, -h), new Vector3(x0, y0 + t, -h)));
                }
        }
        else if (type == Floor) // 4 tiles
        {
            for (int x = 0; x < 2; x++)
                for (int z = 0; z < 2; z++)
                {
                    float x0 = -h + x * h, z0 = -h + z * h;
                    list.Add(Slab(down,
                        new Vector3(x0, 0.05f, z0), new Vector3(x0 + h, 0.05f, z0),
                        new Vector3(x0 + h, 0.05f, z0 + h), new Vector3(x0, 0.05f, z0 + h)));
                }
        }
        else if (type == Stairs) // left half and right half
        {
            for (int x = 0; x < 2; x++)
            {
                float x0 = -h + x * h;
                list.Add(Slab(down,
                    new Vector3(x0, 0, -h), new Vector3(x0 + h, 0, -h),
                    new Vector3(x0 + h, height, h), new Vector3(x0, height, h)));
            }
        }
        else // cone: 4 tiles
        {
            Vector3 top = new Vector3(0, height / 2f, 0);
            Vector3[] c = {
                new Vector3(-h, 0, -h), new Vector3(h, 0, -h),
                new Vector3(h, 0, h), new Vector3(-h, 0, h) };
            for (int i = 0; i < 4; i++)
                list.Add(Slab(down, c[i], c[(i + 1) % 4], top));
        }
        return list.ToArray();
    }

    // turns a flat shape into a solid slab, slightly shrunk so you can see each tile
    Mesh Slab(Vector3 depth, params Vector3[] front)
    {
        int n = front.Length;
        Vector3 faceMiddle = Vector3.zero;
        foreach (Vector3 v in front) faceMiddle += v / n;

        Vector3[] back = new Vector3[n];
        for (int i = 0; i < n; i++)
        {
            front[i] = Vector3.Lerp(front[i], faceMiddle, 0.015f);
            back[i] = front[i] + depth;
        }
        Vector3 middle = faceMiddle + depth / 2f;

        var verts = new List<Vector3>();
        var tris = new List<int>();
        AddFace(verts, tris, middle, front);
        AddFace(verts, tris, middle, back);
        for (int i = 0; i < n; i++)
            AddFace(verts, tris, middle, front[i], front[(i + 1) % n], back[(i + 1) % n], back[i]);

        Mesh mesh = new Mesh();
        mesh.SetVertices(verts);
        mesh.SetTriangles(tris, 0);
        mesh.RecalculateNormals();
        return mesh;
    }

    void AddFace(List<Vector3> verts, List<int> tris, Vector3 middle, params Vector3[] p)
    {
        Vector3 faceCenter = Vector3.zero;
        foreach (Vector3 v in p) faceCenter += v / p.Length;
        bool flip = Vector3.Dot(Vector3.Cross(p[1] - p[0], p[2] - p[0]), faceCenter - middle) < 0;

        int start = verts.Count;
        verts.AddRange(p);
        for (int i = 1; i < p.Length - 1; i++)
        {
            tris.Add(start);
            tris.Add(start + (flip ? i + 1 : i));
            tris.Add(start + (flip ? i : i + 1));
        }
    }

    void OnGUI()
    {
        // crosshair
        GUI.DrawTexture(new Rect(Screen.width / 2 - 3, Screen.height / 2 - 3, 6, 6), Texture2D.whiteTexture);
        string text = editing ? "EDIT: click/drag tiles, R rotate stairs, G confirm"
            : selected > 0 ? names[selected] + ": hold left click"
            : "Z Wall  X Floor  C Stairs  V Cone  |  G Edit  F Delete";
        GUI.Box(new Rect(Screen.width / 2 - 200, Screen.height - 50, 400, 28), text);
    }
}