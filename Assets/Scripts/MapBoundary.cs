using System.Collections.Generic;
using UnityEngine;

public class MapBoundary : MonoBehaviour
{
    public enum Side { Left, Right, Back, Front }
    public Side doorSide = Side.Left;
    public Transform launchPlatform;
    public float gapPadding = 2f;
    public float extraHeight = 100f;
    public float thickness = 10f;
    [Range(0f, 0.3f)] public float insetPercent = 0.05f;

    private readonly List<GameObject> made = new List<GameObject>();

    void Awake()
    {
        foreach (Bounds wall in GetWalls())
        {
            GameObject go = new GameObject("Boundary Wall");
            go.transform.position = wall.center;
            go.AddComponent<BoxCollider>().size = wall.size;
            made.Add(go);
        }
    }

    public void SetWalls(bool on)
    {
        foreach (GameObject go in made) go.SetActive(on);
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        foreach (Bounds wall in GetWalls())
            Gizmos.DrawWireCube(wall.center, wall.size);
    }

    List<Bounds> GetWalls()
    {
        List<Bounds> walls = new List<Bounds>();
        if (!TryGetBounds(transform, out Bounds map)) return walls;

        float insetX = map.size.x * insetPercent;
        float insetZ = map.size.z * insetPercent;
        float left = map.min.x + insetX, right = map.max.x - insetX;
        float back = map.min.z + insetZ, front = map.max.z - insetZ;
        float height = map.size.y + extraHeight;
        float y = map.min.y + height / 2f;

        int doorWall = -1;
        Bounds pad = new Bounds();
        if (launchPlatform != null && TryGetBounds(launchPlatform, out pad))
            doorWall = (int)doorSide;

        float[] positions = { left, right, back, front };
        for (int i = 0; i < 4; i++)
        {
            bool runsAlongZ = i < 2;
            float start = runsAlongZ ? back : left;
            float end = runsAlongZ ? front : right;

            if (i == doorWall)
            {
                float gapStart = (runsAlongZ ? pad.min.z : pad.min.x) - gapPadding;
                float gapEnd = (runsAlongZ ? pad.max.z : pad.max.x) + gapPadding;
                AddWall(walls, runsAlongZ, positions[i], start, Mathf.Min(gapStart, end), y, height);
                AddWall(walls, runsAlongZ, positions[i], Mathf.Max(gapEnd, start), end, y, height);
            }
            else
            {
                AddWall(walls, runsAlongZ, positions[i], start, end, y, height);
            }
        }
        return walls;
    }

    void AddWall(List<Bounds> walls, bool runsAlongZ, float position, float start, float end, float y, float height)
    {
        float length = end - start;
        if (length <= 0f) return;

        float middle = (start + end) / 2f;
        Vector3 center = runsAlongZ ? new Vector3(position, y, middle) : new Vector3(middle, y, position);
        Vector3 size = runsAlongZ ? new Vector3(thickness, height, length) : new Vector3(length, height, thickness);
        walls.Add(new Bounds(center, size));
    }

    bool TryGetBounds(Transform root, out Bounds bounds)
    {
        Renderer[] renderers = root.GetComponentsInChildren<Renderer>();
        bounds = new Bounds();
        if (renderers.Length == 0) return false;

        bounds = renderers[0].bounds;
        foreach (Renderer r in renderers) bounds.Encapsulate(r.bounds);
        return true;
    }
}