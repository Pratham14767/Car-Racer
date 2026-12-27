using System;
using UnityEngine;

public class CarController : MonoBehaviour
{
    public float maxSpeed = 25f;
    public float acceleration = 18f;
    public float steerSpeed = 70f;
    public float drag = 8f;
    public float suspensionTravel = 0.3f;

    public Transform wheelFL;
    public Transform wheelFR;
    public Transform wheelRL;
    public Transform wheelRR;

    private Rigidbody rb;
    public float speed;
    private float wheelSpin;
    private Quaternion startFL, startFR, startRL, startRR;
    private Vector3 posFL, posFR, posRL, posRR;
    private float radiusFL, radiusFR, radiusRL, radiusRR;

    void Start()
    {
        rb = GetComponent<Rigidbody>();
        startFL = wheelFL.localRotation;
        startFR = wheelFR.localRotation;
        startRL = wheelRL.localRotation;
        startRR = wheelRR.localRotation;
        posFL = wheelFL.localPosition;
        posFR = wheelFR.localPosition;
        posRL = wheelRL.localPosition;
        posRR = wheelRR.localPosition;
        radiusFL = WheelRadius(wheelFL);
        radiusFR = WheelRadius(wheelFR);
        radiusRL = WheelRadius(wheelRL);
        radiusRR = WheelRadius(wheelRR);
    }

    void FixedUpdate()
    {
        float moveInput = Input.GetAxis("Vertical");
        float steerInput = Input.GetAxis("Horizontal");

        if (moveInput != 0)
            speed += moveInput * acceleration * Time.fixedDeltaTime;
        else
            speed = Mathf.MoveTowards(speed, 0, drag * Time.fixedDeltaTime);

                speed = Mathf.Clamp(speed, -maxSpeed, maxSpeed);

        float turn = 0f;
        if (Math.Abs(speed) > 0.1f)
        turn = steerInput * steerSpeed * Time.fixedDeltaTime * Mathf.Sign(speed);

        Vector3 groundUp = Vector3.up;
        float closest = Mathf.Infinity;
        foreach (RaycastHit h in Physics.RaycastAll(transform.position + Vector3.up,Vector3.down, 5f))
        {
            if (h.rigidbody == rb || h.normal.y < 0.5f || h.distance >= closest) continue;
            closest = h.distance;
            groundUp = h.normal;
        }
        Quaternion turned = Quaternion.AngleAxis(turn, Vector3.up) * rb.rotation;
        Quaternion aligned = Quaternion.FromToRotation(turned * Vector3.up, groundUp) * turned;
        rb.MoveRotation(Quaternion.Slerp(turned, aligned, 8f *Time.fixedDeltaTime));
        rb.angularVelocity = Vector3.zero;

        Vector3 velocity = -transform.forward * speed;
        velocity.y = rb.velocity.y;
        rb.velocity = velocity;
        PlaceWheel(wheelFL, posFL, radiusFL);
        PlaceWheel(wheelFR, posFR, radiusFR);
        PlaceWheel(wheelRL, posRL, radiusRL);
        PlaceWheel(wheelRR, posRR, radiusRR);


        wheelSpin -= speed * Time.fixedDeltaTime * 120f;
        Quaternion spin = Quaternion.Euler(wheelSpin, 0, 0);
        Quaternion steer = Quaternion.Euler(0, steerInput * 30f, 0);
        wheelFL.localRotation = steer * startFL * spin;
        wheelFR.localRotation = steer * startFR * spin;
        wheelRL.localRotation = startRL * spin;
        wheelRR.localRotation = startRR * spin;
    }
    float WheelRadius(Transform wheel)
    {
     Renderer r = wheel.GetComponentInChildren<Renderer>();
     return r != null ? r.bounds.extents.y : 0.5f;   
    }

    void PlaceWheel(Transform wheel, Vector3 startPos, float radius)
    {
        Vector3 raystart = wheel.parent.TransformPoint(startPos) + transform.up;
        float best = Mathf.Infinity;
        Vector3 contact = Vector3.zero;
        foreach(RaycastHit h in Physics.RaycastAll(raystart, -transform.up, 4f))
        {
            if (h.rigidbody == rb || h.distance>= best) continue;
            best = h.distance;
            contact = h.point;
        }

        Vector3 target = startPos;
        if ( best < Mathf.Infinity)
        {
            float groundY = wheel.parent.InverseTransformPoint(contact + transform.up * radius).y;
            target.y = Mathf.Clamp(groundY, startPos.y - suspensionTravel, startPos.y + suspensionTravel);
        }
        else
        {
            target.y = startPos.y - suspensionTravel;
        }
        wheel.localPosition = Vector3.Lerp(wheel.localPosition, target, 20f * Time.fixedDeltaTime);

    }
    }
