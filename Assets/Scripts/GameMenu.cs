using System;
using System.Collections;
using System.Collections.Generic;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.SceneManagement;

public class GameMenu : MonoBehaviour
{

    [System.Serializable]
    public class Map
    {
        public string name = "Mountain";
        public string scene = "Mountain";
    }

    public string title = "CAR Racer";

    public string freeDriveScene = "FreeBuild";

    public Map[] maps;

    [TextArea(5, 15)] public string credits = "Made by Pratham";

    enum Page { Main, Maps, Settings, Credits }

    Page page;

    float volume;

    GUIStyle big, small, button;
    // Start is called before the first frame update
    void Start()
    {

        Time.timeScale = 1f;
        TimeTrial.MenuOpen = true;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        volume = PlayerPrefs.GetFloat("volume", 1f);
        AudioListener.volume = volume;
    }

    string Format(float t)
    {
        int minutes = (int)(t / 60f);
        return minutes + ":" + (t % 60f).ToString("00.00");
    }

     void MakeStyles()
    {
        float s = Screen.height / 1080f;
        big = new GUIStyle(GUI.skin.label) { fontSize = (int)(64 * s), fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter, wordWrap = true };
        small = new GUIStyle(big) { fontSize = (int)(26 * s), fontStyle = FontStyle.Normal };
        button = new GUIStyle(GUI.skin.button) { fontSize = (int)(32 * s) };
        big.normal.textColor = small.normal.textColor = Color.white;
    }


    void Label(float y, float h, string text, GUIStyle style)
        {
            GUI.Label(new Rect(Screen.width * 0.1f, y, Screen.width * 0.8f, h), text, style);
        }

        bool Button(float y , string text)
        {
            float w = Screen.width * 0.3f, h = Screen.height * 0.07f;
            return GUI.Button(new Rect((Screen.width - w) / 2f, y, w, h), text, button);
        }


        void OnGui()
        {
            if(big == null || big.fontSize != (int)(64 * Screen.height / 1080f)) MakeStyles();
            float H = Screen.height;

            GUI.color = new Color(0f, 0f, 0f, 0.5f);
            GUI.DrawTexture( new Rect(0, 0, Screen.width, H), Texture2D.whiteTexture);
            GUI.color = Color.white;

            if (page == Page.Main)
            {
                Label(H * 0.15f, H * 0.15f, title, big);
                if (Button(H * 0.38f, "Free Drive")) SceneManager.LoadScene(freeDriveScene);
                if (Button(H * 0.48f, "Time Trial")) page = Page.Maps;
                if (Button(H * 0.58f, "Settings")) page = Page.Settings;
                if (Button(H * 0.68f, "Quit")) Application.Quit();
            }
            else if (page == Page.Maps)
            {
                Label(H * 0.12f, H * 0.12f, "Choose a map", big);
                for (int i = 0; maps != null && i < maps.Length; i++)
                {
                    float b = PlayerPrefs.GetFloat("best_" + maps[i].scene, 0f);
                    string text = maps[i].name + (b > 0f ? " ( best " + Format(b) + ")" : "");
                    if (Button(H * (0.3f + i * 0.0f), text)) SceneManager.LoadScene(maps[i].scene);
                }
                if (Button(H* 0.08f, "Back")) page = Page.Main;
            }
            else if (page == Page.Settings)
            {
                Label(H * 0.12f, H * 0.1f, "Settings", big);
            Label(H * 0.3f, H * 0.06f, "Master volume  " + Mathf.RoundToInt(volume * 100f) + "%", small);
            float w = Screen.width * 0.3f;
            float v = GUI.HorizontalSlider(new Rect((Screen.width - w) / 2f, H * 0.38f, w, H * 0.04f), volume, 0f, 1f);
                {
                    volume = v;
                    AudioListener.volume = volume;
                    PlayerPrefs.SetFloat("Volume", volume);
                }
                if(Button(H * 0.5f, "Credits")) page = Page.Credits;
                if (Button(H * 0.8f, "Back")) page = Page.Main;
            }
            else
            {
                Label(H * 0.1f, H * 0.1f, "Credits", big);
                Label(H * 0.22f, H * 0.5f, credits, small);
                if(Button(H * 0.8f, "Back")) page = Page.Settings;
            }
        }
    
    }