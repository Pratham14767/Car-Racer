using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Tilemaps;

// Put this on Car Model.
// Z wall, X floor, C stairs, V cone (same key again = put away). Hold LEFT MOUSE to build.
// G = edit mode (click or drag over tiles, R rotates stairs). F = delete piece under mouse.
public class BuildSystem : MonoBehaviour
{
    public float cell = 8f;
    public float height= 4f;
    public float thickness = 0.3f;
    public float lifetime = 5f;
    public float popTime = 0.12f;
    public float buildDelay = 0.15f;
    public int maxPieces = 30;
    const int Wall = 1, Floor = 2, Stairs = 3, Cone = 4;
    const int IgnoreRaycastLayer = 2;

    class Piece
    {
        public int type;
        public Vector3 spot;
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
        rb.GetComponent<Rigidbody>();
        cam = Camera.main != null ? Camera.main : FindFirstObjectByType<Camera>();


    }



































}