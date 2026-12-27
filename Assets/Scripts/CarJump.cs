using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Android;

public class CarJump : MonoBehaviour
{
    public float jumpSpeed = 10f;
    
    private Rigidbody rb;
    private CapsuleCollider capsule;
    private readonly RaycastHit[] hits = new RaycastHit[16];
    private bool jumpPressed;
    private float nextJump;
    // Start is called before the first frame update
    void Start()
    {
        rb = GetComponent<Rigidbody>();
        capsule = GetComponent<CapsuleCollider>();
    }

    // Update is called once per frame
    void Update()
    {
        if (Input.GetKeyDown(KeyCode.Space)) jumpPressed = true;
    }

    void FixedUpdate()
{
    if (!jumpPressed) return;
    jumpPressed = false;
    if (Time.time < nextJump || !OnGround()) return;
    Vector3 v = rb.velocity;
    v.y = jumpSpeed;
    rb.velocity = v;
    nextJump = Time.time + 0.4f;
}
bool OnGround()
    {
        Vector3 center = transform.TransformPoint(capsule.center);
        float reach = capsule.radius * transform.lossyScale.y + 0.6f;
        int count = Physics.RaycastNonAlloc(center, Vector3.down, hits, reach,
            Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
        for(int i = 0; i< count; i++)
        if (hits[i].rigidbody != rb) return true;
        return false;
    }
}
