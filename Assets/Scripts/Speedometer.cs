using UnityEngine;

// Put this on Car Model.
public class Speedometer : MonoBehaviour
{
    public float dialMax = 160f;   // highest number on the dial (km/h)
    public float unitsToKmh = 3.6f;
    public float size = 220f;

    private Rigidbody rb;
    private float normalTop;
    private float shown;
    private GUIStyle big, small;
    private Texture2D circle;

    void Start()
    {
        rb = GetComponent<Rigidbody>();
        normalTop = GetComponent<CarController>().maxSpeed * unitsToKmh; // before any boost

        circle = new Texture2D(256, 256, TextureFormat.RGBA32, false);
        circle.wrapMode = TextureWrapMode.Clamp;
        for (int x = 0; x < 256; x++)
        {
            for (int y = 0; y < 256; y++)
            {
                float d = Vector2.Distance(new Vector2(x, y), new Vector2(127.5f, 127.5f));
                circle.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.Clamp01(127.5f - d)));
            }
        }
        circle.Apply();
    }

    void Update()
    {
        // real movement speed, ignoring falling and jumping
        Vector3 v = rb.velocity;
        v.y = 0f;
        shown = Mathf.Lerp(shown, v.magnitude * unitsToKmh, 1f - Mathf.Exp(-12f * Time.deltaTime));
    }

    void OnGUI()
    {
        if (big == null)
        {
            big = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontSize = 34, fontStyle = FontStyle.Bold };
            small = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontSize = 12 };
            big.normal.textColor = Color.white;
            small.normal.textColor = Color.white;
        }

        Vector2 c = new Vector2(Screen.width - size / 2f - 20f, Screen.height - size / 2f - 20f);
        float r = size / 2f;
        Color boostColor = shown > normalTop + 3f ? Color.cyan : Color.white;

        GUI.color = new Color(0f, 0f, 0f, 0.5f);
        GUI.DrawTexture(new Rect(c.x - r, c.y - r, size, size), circle);

        // tick marks and numbers
        for (int kmh = 0; kmh <= dialMax; kmh += 20)
        {
            float a = Angle(kmh);
            Bar(c, a, r - 18f, 12f, 3f, kmh > normalTop ? Color.cyan : Color.white);

            float rad = a * Mathf.Deg2Rad;
            Vector2 p = c + new Vector2(Mathf.Sin(rad), -Mathf.Cos(rad)) * (r - 32f);
            GUI.color = Color.white;
            GUI.Label(new Rect(p.x - 20f, p.y - 10f, 40f, 20f), kmh.ToString(), small);
        }

        // needle
        Bar(c, Angle(shown), 0f, r - 45f, 5f, boostColor == Color.cyan ? Color.cyan : Color.red);

        GUI.color = boostColor;
        GUI.Label(new Rect(c.x - 60f, c.y + 20f, 120f, 40f), Mathf.RoundToInt(shown).ToString(), big);
        GUI.Label(new Rect(c.x - 60f, c.y + 56f, 120f, 20f), "km/h", small);
        GUI.color = Color.white;
    }

    // 0 sits bottom left, max sits bottom right
    float Angle(float kmh)
    {
        return Mathf.Lerp(-135f, 135f, kmh / dialMax);
    }

    void Bar(Vector2 center, float angle, float start, float length, float width, Color color)
    {
        Matrix4x4 old = GUI.matrix;
        GUIUtility.RotateAroundPivot(angle, center);
        GUI.color = color;
        GUI.DrawTexture(new Rect(center.x - width / 2f, center.y - start - length, width, length), Texture2D.whiteTexture);
        GUI.matrix = old;
    }
}