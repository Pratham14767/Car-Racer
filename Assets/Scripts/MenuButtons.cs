using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class MenuButtons : MonoBehaviour
{
    public string gameScene = "Main Scene";

    public Slider volumeSlider;

    // Start is called before the first frame update
    void Start()
    {
        Time.timeScale = 1f;
        TimeTrial.MenuOpen = true;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        float volume = PlayerPrefs.GetFloat("volume", 1f);
        AudioListener.volume =  volume;
        if (volumeSlider != null) volumeSlider.SetValueWithoutNotify(volume);    
    }

public void FreeBuild()
    {
          TimeTrial.Choice = -1;
        TimeTrial.FromMenu = true;
        SceneManager.LoadScene(gameScene);
    }

    public void Race(int track)
    {
        TimeTrial.Choice = track;
        TimeTrial.FromMenu = true;
        SceneManager.LoadScene(gameScene);
    }

    public void OpenScene(string scene)
    {
        SceneManager.LoadScene(scene);
    }

    public void SetVolume(float volume)
    {
        AudioListener.volume = volume;
        PlayerPrefs.SetFloat("volume", volume);
    }

    public void Quit()
    {
        Application.Quit();
    }
}