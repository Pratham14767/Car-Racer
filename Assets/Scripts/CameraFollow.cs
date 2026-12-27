using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class CameraFollow : MonoBehaviour
{
    public Transform target;
    public CarController car;
    public Vector3 offset = new Vector3(0, 4, 8);
    public float smooth = 12f;

    private float currentZ;
    private Vector3 smoothedTarget;

    void Start()
    {
        currentZ = offset.z;
        smoothedTarget = target.position;
        transform.position = target.TransformPoint(offset);
        transform.LookAt(target.position + Vector3.up * 1.5f);
    }

    void LateUpdate()
    {
        float targetZ = (car != null && car.speed < -1f) ? -offset.z : offset.z;
        currentZ = Mathf.Lerp(currentZ, targetZ, 3f * Time.deltaTime);

        smoothedTarget = Vector3.Lerp(smoothedTarget, target.position, 1f - Mathf.Exp(-10f * Time.deltaTime));
        Vector3 off = new Vector3(offset.x, offset.y, currentZ);    
        Vector3 desired = smoothedTarget + target.TransformDirection(off);
        desired.y = smoothedTarget.y + offset.y;

       float t = 1f - Mathf.Exp(-smooth * Time.deltaTime);
       transform.position = Vector3.Lerp(transform.position, desired, t);
        transform.LookAt(smoothedTarget + Vector3.up * 1.5f);
    }
}