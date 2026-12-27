using UnityEngine;

// Put this on Car Model, next to CarController.
public class NitroBoost : MonoBehaviour
{
    public KeyCode boostKey = KeyCode.LeftShift;
    public float boostMultiplier = 1.5f;   // top speed while boosting
    public float boostAcceleration = 30f;  // extra push
    public float boostSeconds = 3f;        // how long a full bar lasts
    public float rechargeSeconds = 6f;     // time to refill
    public float extraFov = 15f;           // camera "speed" effect

    // Flame position on the car (+Z is the back of your model)
    public Vector3 exhaustOffset = new Vector3(0.6f, -0.6f, 2.65f);

    private CarController car;
    private Camera cam;
    private float normalMaxSpeed;
    private float normalFov;
    private float fuel = 1f;
    private bool empty;
    private bool boosting;
    private ParticleSystem leftFlame, rightFlame;

    void Start()
    {
        car = GetComponent<CarController>();
        normalMaxSpeed = car.maxSpeed;

        cam = Camera.main != null ? Camera.main : FindFirstObjectByType<Camera>();
        if (cam != null) normalFov = cam.fieldOfView;

        Material flameMaterial = MakeFlameMaterial();
        Vector3 left = new Vector3(-exhaustOffset.x, exhaustOffset.y, exhaustOffset.z);
        leftFlame = MakeFlame("NitroLeft", left, flameMaterial);
        rightFlame = MakeFlame("NitroRight", exhaustOffset, flameMaterial);
    }

    void FixedUpdate()
    {
        if (fuel <= 0f) empty = true;
        if (fuel > 0.25f) empty = false;

        boosting = Input.GetKey(boostKey) && !empty && car.speed >= 0f;

        if (boosting)
        {
            fuel -= Time.fixedDeltaTime / boostSeconds;
            car.maxSpeed = normalMaxSpeed * boostMultiplier;
            car.speed = Mathf.Min(car.speed + boostAcceleration * Time.fixedDeltaTime, car.maxSpeed);
        }
        else
        {
            fuel += Time.fixedDeltaTime / rechargeSeconds;
            // slow back down smoothly instead of snapping
            car.maxSpeed = Mathf.MoveTowards(car.maxSpeed, normalMaxSpeed, 15f * Time.fixedDeltaTime);
        }
        fuel = Mathf.Clamp01(fuel);
    }

    void Update()
    {
        SetFlame(leftFlame);
        SetFlame(rightFlame);

        if (cam != null)
        {
            float targetFov = boosting ? normalFov + extraFov : normalFov;
            cam.fieldOfView = Mathf.Lerp(cam.fieldOfView, targetFov, 6f * Time.deltaTime);
        }
    }

    void SetFlame(ParticleSystem flame)
    {
        var emission = flame.emission;
        emission.rateOverTime = boosting ? 120f : 0f;
    }

    ParticleSystem MakeFlame(string flameName, Vector3 localPos, Material material)
    {
        GameObject go = new GameObject(flameName);
        go.transform.SetParent(transform, false);
        go.transform.localPosition = localPos;

        ParticleSystem ps = go.AddComponent<ParticleSystem>();

        var main = ps.main;
        main.startLifetime = 0.18f;
        main.startSpeed = 9f;
        main.startSize = 0.6f;
        main.startColor = new ParticleSystem.MinMaxGradient(
            new Color(0.2f, 0.8f, 1f), new Color(0.6f, 0.3f, 1f));

        var emission = ps.emission;
        emission.rateOverTime = 0f;

        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Cone;
        shape.angle = 6f;
        shape.radius = 0.1f;

        var size = ps.sizeOverLifetime;
        size.enabled = true;
        size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 0.1f));

        var color = ps.colorOverLifetime;
        color.enabled = true;
        Gradient fade = new Gradient();
        fade.SetKeys(
            new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
            new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0f, 1f) });
        color.color = fade;

        go.GetComponent<ParticleSystemRenderer>().material = material;
        return ps;
    }

    Material MakeFlameMaterial()
    {
        // soft round dot, made in code so you need no image files
        Texture2D dot = new Texture2D(64, 64, TextureFormat.RGBA32, false);
        dot.wrapMode = TextureWrapMode.Clamp;
        for (int x = 0; x < 64; x++)
        {
            for (int y = 0; y < 64; y++)
            {
                float d = Vector2.Distance(new Vector2(x, y), new Vector2(31.5f, 31.5f)) / 31.5f;
                dot.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.Clamp01(1f - d)));
            }
        }
        dot.Apply();

        Material m = new Material(Shader.Find("Sprites/Default"));
        m.mainTexture = dot;
        return m;
    }

    void OnGUI()
    {
        GUI.Box(new Rect(20, Screen.height - 50, 304, 28), "");
        Color old = GUI.color;
        GUI.color = empty ? Color.red : Color.cyan;
        GUI.DrawTexture(new Rect(22, Screen.height - 48, 300f * fuel, 24), Texture2D.whiteTexture);
        GUI.color = old;
    }
}
