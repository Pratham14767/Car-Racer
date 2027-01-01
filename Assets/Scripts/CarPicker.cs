using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class CarPicker : MonoBehaviour
{

    public CarController[]cars;

    public  TimeTrial timeTrial;

    public CameraFollow cameraFollow;

void Awake()
    {
        int chosen = Mathf.Clamp(PlayerPrefs.GetInt("car", 0), 0, cars.Length -1);

        for (int i=0; i < cars.Length; i++)

        cars[i].gameObject.SetActive(i == chosen);

        CarController car = cars[chosen];
        timeTrial.car = car;

        cameraFollow.target = car.transform;

        cameraFollow.car = car;
        

    }

}