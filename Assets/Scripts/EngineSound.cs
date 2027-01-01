using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class EngineSound : MonoBehaviour
{
    public AudioClip onLow, onMidHigh, onHigh, offLower, offMidHigh;

    [Range(0f, 1f)] public float volume = 0.5f;
    public bool gearShifts = true;

    public int gears = 4;

    public float idleHz = 150f;

    public float topHz = 620f;

    CarController car;

    AudioSource aOnLow, aOnMid, aOnHigh, aOffLow, aOffMid;

    float normalMax, rpm, throttle;

    // Start is called before the first frame update
    void Start()
    {
        car = GetComponent<CarController>();
        normalMax = car.maxSpeed;


        aOnLow = Make(onLow);
        aOnMid = Make(onMidHigh);
          aOnHigh = Make(onHigh);
        aOffLow = Make(offLower);
        aOffMid = Make(offMidHigh);
    }


    AudioSource Make(AudioClip clip)
    {
        AudioSource s= gameObject.AddComponent<AudioSource>();
        s.clip = clip;
        s.loop = true;
        s.playOnAwake = false;
        s.spatialBlend = 0f;
        s.dopplerLevel = 0f;
        s.volume = 0f;
        if(clip != null ) s.Play();
        return s;
    }
    // Update is called once per frame
    void Update()
    {
        AudioListener.pause = Time.timeScale == 0f;

        float gas = Mathf.Abs(Input.GetAxis("Vertical"));
        float speed01 = Mathf.Abs(car.speed) / normalMax;


        float target;        
        if(!car.enabled) target = gas > 0.1f ? 0.7f : 0f;
        else if (gearShifts && speed01 < 1f)
        {
            float g = speed01 * gears;
            int gear = Mathf.Min((int)g, gears -1);
            float within = g - gear;
            target = gear == 0 ? within : Mathf.Lerp(0.3f, 1f, within);
        }
        else target = Mathf.Min(speed01, 1.3f);

        float rate = target > rpm ? 2.5f : 1.8f;
        rpm = Mathf.MoveTowards(rpm, target, rate * Time.deltaTime);
        throttle = Mathf.MoveTowards(throttle, gas > 0.1f ? 1f : 0f, 4f * Time.deltaTime);


        float hz = Mathf.LerpUnclamped(idleHz, topHz, rpm);

        float wLow = Mathf.Clamp01(1f - rpm * 2f);
        float wMid = Mathf.Clamp01(1f - Mathf.Abs(rpm - 0.05f) * 2f);
        float wHigh = Mathf.Clamp01((rpm - 0.5f) * 2f);
        float wOffLow = Mathf.Clamp01(1f - rpm * 1.6f);
        float wOffMid = 1f - wOffLow;

        Set(aOnLow, 210f, hz, wLow * throttle * 1.4f);
        Set(aOnMid, 361f, hz, wMid * throttle);
        Set(aOnHigh, 617f, hz, wHigh * throttle * 0.8f);
        Set(aOffLow, 211f, hz, wOffLow * (1f - throttle) * 2f);
        Set(aOffMid, 378f, hz, wOffMid * (1f - throttle));
    }

    void Set(AudioSource s, float clipHz, float hz, float weight)
    {
        if (s.clip == null) return;
        s.pitch = Mathf.Clamp(hz / clipHz, 0.5f, 2f);
        s.volume = Mathf.Clamp01(weight * volume);
    }
}
