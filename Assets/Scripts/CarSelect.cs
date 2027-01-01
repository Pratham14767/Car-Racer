using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TMPro;

public class CarSelect : MonoBehaviour
{

    public GameObject[] cars;

    public string[] carNames;

    public TMP_Text nameText;

    public TMP_Text equipText;

    public bool showAllAtOnce = true;

    public float spinSpeed = 40f;

    public float liftSelected = 0.5f;

    int shown;

    Vector3[] startPos;

    Quaternion[] startRot;


    // Start is called before the first frame update
    void Start()
    {
        startPos = new Vector3[cars.Length];
        startRot = new Quaternion[cars.Length];

        for(int i = 0 ; i < cars.Length; i++)
        {
            startPos[i] = cars[i].transform.position;

            startRot[i] = cars[i].transform.rotation;
        }    

        shown = Mathf.Clamp(PlayerPrefs.GetInt("car", 0), 0, cars.Length - 1);
        Show();

    }

    // Update is called once per frame
    void Update()
    {
        cars[shown].transform.Rotate(0f, spinSpeed * Time.deltaTime, 0f, Space.World);

        if (Input.GetMouseButtonDown(0) && Camera.main != null)
        {
            Ray ray = Camera.main.ScreenPointToRay(Input.mousePosition);
            if (Physics.Raycast(ray, out RaycastHit hit, 500f))
            {
                for (int i= 0; i < cars.Length; i++)

                if (hit.transform.IsChildOf(cars[i].transform)) Select(i);
            }
        }
    }

    public void Next()
    {
        Select((shown + 1) % cars.Length);
    }

    public void Previous()
    {
        Select((shown - 1 + cars.Length) % cars.Length);
    }

    public void Select(int index)
    {
        if (index == shown) return;

        cars[shown].transform.SetPositionAndRotation(startPos[shown], startRot[shown]);

        shown = Mathf.Clamp(index, 0, cars.Length - 1);
        Show();
    }

    public void Equip()
    {
        PlayerPrefs.SetInt("car", shown);

        PlayerPrefs.Save();

        Show();
    }

    void Show()
    {
        for (int i = 0; i< cars.Length; i++)
        {
            cars[i].SetActive(showAllAtOnce || i == shown);

            cars[i].transform.position = startPos[i] + (i == shown ? Vector3.up * liftSelected : Vector3.zero);


        }

        if (nameText != null)
nameText.text = shown < carNames.Length ? carNames[shown] : "Car " + (shown + 1);

        if(equipText != null)
        {
            equipText.text = PlayerPrefs.GetInt("car", 0) == shown ? "Equipped" : "Equip";
        }
    }
}
