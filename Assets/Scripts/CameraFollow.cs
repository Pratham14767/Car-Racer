using UnityEngine;

public class CameraFollow : MonoBehaviour
{
    public Transform target;
    public CarController car;
    public float distance = 9f;
    public float startPitch = 17f;
    public float sensitivity = 3f;

    private float mouseYaw;
    private float pitch;
    private float reverseYaw;
    private Vector3 smoothedTarget;

    void Start()
    {
        pitch = startPitch;
        smoothedTarget = target.position;
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    void Update()
    {
        // Esc frees the mouse, clicking locks it again
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }
        else if (Input.GetMouseButtonDown(0))
        {
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }
    }

    void LateUpdate()
    {
        if (Cursor.lockState == CursorLockMode.Locked)
        {
            mouseYaw += Input.GetAxis("Mouse X") * sensitivity;
            pitch = Mathf.Clamp(pitch - Input.GetAxis("Mouse Y") * sensitivity, -10f, 75f);
        }

        // turn around when reversing
        float wantedReverse = (car != null && car.speed < -1f) ? 180f : 0f;
        reverseYaw = Mathf.LerpAngle(reverseYaw, wantedReverse, 3f * Time.deltaTime);

        // your car model faces backwards, so forward is -target.forward
        Vector3 f = -target.forward;
        float carYaw = Mathf.Atan2(f.x, f.z) * Mathf.Rad2Deg;

        smoothedTarget = Vector3.Lerp(smoothedTarget, target.position, 1f - Mathf.Exp(-20f * Time.deltaTime));
        Vector3 pivot = smoothedTarget + Vector3.up * 1.5f;

        Quaternion look = Quaternion.Euler(pitch, carYaw + mouseYaw + reverseYaw, 0f);
        transform.SetPositionAndRotation(pivot - look * Vector3.forward * distance, look);
    }
}