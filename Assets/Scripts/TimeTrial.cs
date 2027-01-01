using UnityEngine;
using UnityEngine.SceneManagement;







public class TimeTrial : MonoBehaviour
{
    [System.Serializable]
    public class Track
    {
       
        public string name = "Mountain";
       
        public Transform start;
       
        public Collider finish;

        public float countdown = 5f;


        public Collider[] checkpoints;

        public bool dark;
    }



    public Track[] tracks;

    public Transform freeDriveStart;

    public CarController car;
    public BuildSystem buildSystem;

    public MapBoundary mountainBoundary;
    public float countdown = 5f;

    public float armDistance = 50f;


    public int testChoice = -1;

    public string menuScene = "Menu";

    public Light sun;

    public Camera cam;


    public float darkSunIntensity = 0.35f;

    public Color darkAmbient = new Color(0.08f, 0.08f, 0.1f);

    public static bool MenuOpen = true;

    public static int Choice = -1;

    public static bool FromMenu;

    enum State { Countdown, Racing, Finished, FreeDrive }

    private State state;

    private bool paused;

    private bool settingsOpen;


    private Rigidbody rb;

    private CapsuleCollider capsule;

    private CarJump jump;

    private NitroBoost nitro;

    private float normalMaxSpeed;

    private int current;

    private float goTime, result, best, volume;
    private bool newBest;

    private int nextCheckpoint;
    private bool armed;

    private GUIStyle huge, big, small, button, corner;

    public float sunIntensity;

    private CameraClearFlags clearFlags;

    private Color background, ambientColor;

    private UnityEngine.Rendering.AmbientMode ambientMode;



    void Start()
    {

        rb = car.GetComponent<Rigidbody>();
        capsule = car.GetComponent<CapsuleCollider>();

        jump = car.GetComponent<CarJump>();
        nitro = car.GetComponent<NitroBoost>();

        normalMaxSpeed = car.maxSpeed;

        volume = PlayerPrefs.GetFloat("volume", 1f);

        AudioListener.volume = volume;

        if(sun != null) sunIntensity = sun.intensity;
        if(cam != null) { clearFlags = cam.clearFlags = cam.clearFlags; background = cam.backgroundColor;}

        ambientMode = RenderSettings.ambientMode;

        ambientColor = RenderSettings.ambientLight;


       int choice = FromMenu ? Choice : testChoice;
        FromMenu = false;
        
        if (choice < 0 || tracks == null || choice >= tracks.Length) StartFreeDrive();
        else StartRace(choice);
    }

    bool InGame => state == State.Countdown || state == State.Racing || state == State.FreeDrive;

    void Update()
    {

        if (InGame && Input.GetKeyDown(KeyCode.Escape)) SetPaused(!paused);

        if (paused) return;


        if (state == State.Countdown && Time.time >= goTime)

        {
            SetState(State.Racing);
            SetDriving(true);

        }
        else if (state == State.Racing)
        {
            
            Track t = tracks[current];
            int needed = t.checkpoints == null ? 0 : t.checkpoints.Length;
            if (!armed && Vector3.Distance(car.transform.position, t.start.position) > armDistance) armed = true;
            if(nextCheckpoint < needed && t.checkpoints[nextCheckpoint] != null && capsule.bounds.Intersects(t.checkpoints[nextCheckpoint].bounds)) nextCheckpoint++;
            if (armed && nextCheckpoint >= needed && capsule.bounds.Intersects(t.finish.bounds)) Finish();
            else if (Input.GetKeyDown(KeyCode.R)) StartRace(current);
        

        }
        else if (state == State.Finished && Input.GetKeyDown(KeyCode.R)) StartRace(current);

                else if (state == State.FreeDrive && Input.GetKeyDown(KeyCode.R)) Respawn();
    }

    void SetState(State s)
    {

        state = s;

        UpdateMenuOpen();
    }

    void SetPaused(bool on)
    {
        paused = on;

        settingsOpen = false;

        Time.timeScale = on ? 0f : 1f;
        UpdateMenuOpen();

    }



    void UpdateMenuOpen()
    {
        MenuOpen = paused || !InGame;
        if (!MenuOpen)

        {

            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }
    }

    void LoadMenu()
    {
        Time.timeScale = 1f;

        MenuOpen = true;
        SceneManager.LoadScene(menuScene);
    }

        void Respawn()
    {
        if (!rb.isKinematic)
        {
            rb.velocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;
        }
        car.speed = 0f;
        PlaceAtStart(freeDriveStart);
    }

    void StartFreeDrive()

    {

        SetDark(false);

        if (mountainBoundary != null) mountainBoundary.SetWalls(false);
        PlaceAtStart(freeDriveStart);

        SetDriving(true);

        buildSystem.enabled = true;
        SetState(State.FreeDrive);
    }



void SetDark(bool dark)
    {
        if (sun != null) sun.intensity = dark ? darkSunIntensity : sunIntensity;
        if(cam != null)
        {
            
            cam.clearFlags = dark ? CameraClearFlags.SolidColor : clearFlags;
            cam.backgroundColor = dark ? darkAmbient : ambientColor;
        }
        RenderSettings.ambientMode = dark ? UnityEngine.Rendering.AmbientMode.Flat : ambientMode;
        RenderSettings.ambientLight = dark ? darkAmbient : ambientColor;
    }

    void StartRace(int index)
    {
        paused = false;

        Time.timeScale = 1f;
        current = index;

        SetDark(tracks[index].dark);

        if (mountainBoundary != null) mountainBoundary.SetWalls(true);
        buildSystem.enabled = false;
        SetDriving(false);
        PlaceAtStart(tracks[index].start);

        best = PlayerPrefs.GetFloat("best_" + tracks[index].name, 0f);
        nextCheckpoint = 0;
        armed = false;
        goTime = Time.time + countdown;

        SetState(State.Countdown);
    }

    void Finish()
    {

        result = Time.time - goTime;
        SetDriving(false);
        newBest = best <= 0f || result < best;
        if (newBest)

        {
            best = result;

            PlayerPrefs.SetFloat("best_" + tracks[current].name, best);
            PlayerPrefs.Save();
        }
        SetState(State.Finished);
    }


    void SetDriving(bool on)
    {
        if (!on && !rb.isKinematic)
        {

            rb.velocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;

        }
        rb.isKinematic = !on;

        car.speed = 0f;

        car.maxSpeed = normalMaxSpeed;

        car.enabled = on;

        if (jump != null) jump.enabled = on;

        if (nitro != null) nitro.enabled = on;
    }

    void PlaceAtStart(Transform start)
    {
        if (start == null) return;
        Quaternion rot = Quaternion.LookRotation(-start.forward, Vector3.up);

        Vector3 pos = start.position;


        float bottom = (capsule.center.y - capsule.radius) * car.transform.lossyScale.y;

        float closest = Mathf.Infinity;
        foreach (RaycastHit h in Physics.RaycastAll(pos + Vector3.up * 5f, Vector3.down, 50f,
                     Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
        {
            if (h.rigidbody == rb || h.distance >= closest) continue;
            closest = h.distance;

            pos.y = h.point.y - bottom + 0.05f;
        }

        rb.position = pos;

        rb.rotation = rot;
        car.transform.SetPositionAndRotation(pos, rot);
    }




    string Format(float t)
    {

        int minutes = (int)(t / 60f);

        return minutes + ":" + (t % 60f).ToString("00.00");
    }

    void MakeStyles()
    {
        float s = Screen.height / 1080f;

        huge = new GUIStyle(GUI.skin.label) { fontSize = (int)(160 * s), fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter, wordWrap = true };
        big = new GUIStyle(huge) { fontSize = (int)(56 * s) };


        small = new GUIStyle(huge) { fontSize = (int)(26 * s), fontStyle = FontStyle.Normal };


        button = new GUIStyle(GUI.skin.button) { fontSize = (int)(32 * s) };

        corner = new GUIStyle(GUI.skin.button) { fontSize = (int)(22 * s) };
        huge.normal.textColor = big.normal.textColor = small.normal.textColor = Color.white;
    }

    void Label(float y, float h, string text, GUIStyle style)
    {
        GUI.Label(new Rect(Screen.width * 0.1f, y, Screen.width * 0.8f, h), text, style);
    }



    bool Button(float y, string text)
    {
        float w = Screen.width * 0.3f, h = Screen.height * 0.07f;
        return GUI.Button(new Rect((Screen.width - w) / 2f, y, w, h), text, button);
    }


    void Dim()

    {
        GUI.color = new Color(0f, 0f, 0f, 0.65f);

        GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), Texture2D.whiteTexture);
        GUI.color = Color.white;
    }

    void SettingsPanel(float H)
    {
        Label(H * 0.12f, H * 0.1f, "Settings", big);

        Label(H * 0.3f, H * 0.06f, "Master volume  " + Mathf.RoundToInt(volume * 100f) + "%", small);
        float w = Screen.width * 0.3f;
        float v = GUI.HorizontalSlider(new Rect((Screen.width - w) / 2f, H * 0.38f, w, H * 0.04f), volume, 0f, 1f);

        if (!Mathf.Approximately(v, volume))
        {
            volume = v;

            AudioListener.volume = volume;
            PlayerPrefs.SetFloat("volume", volume);
        }

    
    }

       void OnGUI()
    {
        if (huge == null || huge.fontSize != (int)(160 * Screen.height / 1080f)) MakeStyles();
        float H = Screen.height;

        if (InGame && !paused)
        {
            float w = Screen.width * 0.09f, h = H * 0.05f;
            if (GUI.Button(new Rect(Screen.width - w - 15f, 15f, w, h), "Menu (Esc)", corner)) SetPaused(true);
        }

        if (state == State.Countdown)
        {
            Label(H * 0.15f, H * 0.1f, tracks[current].name, big);
            Label(H * 0.3f, H * 0.3f, Mathf.CeilToInt(goTime - Time.time).ToString(), huge);
        }
        else if (state == State.Racing)
        {
            Label(H * 0.02f, H * 0.1f, Format(Time.time - goTime), big);
            if (Time.time - goTime < 1f) Label(H * 0.3f, H * 0.3f, "GO!!!", huge);
            int cp = tracks[current].checkpoints == null ? 0 : tracks[current].checkpoints.Length;
            Label(H * 0.1f, H * 0.05f, cp > 0 ? "Checkpoint " + nextCheckpoint + "/" + cp + "    R restart" : "R restart", small);
        }
        else if (state == State.FreeDrive)
        {
            Label(H * 0.02f, H * 0.05f, "R respawn", small);
        }

        if (paused)
        {
            Dim();
            if (settingsOpen)
            {
                SettingsPanel(H);
                if (Button(H * 0.8f, "Back")) settingsOpen = false;
                return;
            }
            Label(H * 0.15f, H * 0.1f, "Paused", big);
            if (Button(H * 0.35f, "Resume")) SetPaused(false);
            if (state == State.FreeDrive)
            {
                if (Button(H * 0.45f, "Respawn")) { SetPaused(false); Respawn(); }
            }
            else if (Button(H * 0.45f, "Restart race")) StartRace(current);
            if (Button(H * 0.55f, "Settings")) settingsOpen = true;
            if (Button(H * 0.65f, "Main menu")) LoadMenu();
            return;
        }

        if (state == State.Finished)
        {
            Dim();
            Label(H * 0.12f, H * 0.1f, "FINISH", big);
            Label(H * 0.22f, H * 0.25f, Format(result), huge);
            Label(H * 0.46f, H * 0.08f, newBest ? "NEW BEST!" : "Best: " + Format(best), big);
            if (Button(H * 0.62f, "Retry")) StartRace(current);
            if (Button(H * 0.72f, "Main menu")) LoadMenu();
        }
    }
}