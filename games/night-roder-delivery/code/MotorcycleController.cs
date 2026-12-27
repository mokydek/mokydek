using UnityEngine;

public class MotorcycleController : MonoBehaviour
{
    [Header("Movement Settings")]
    public float acceleration = 500f;
    public float turnSpeed = 100f;

    [Header("Wheel References")]
    public Transform frontWheel;
    public Transform rearWheel;

    [Header("Wheel Rotation")]
    public float wheelRotationSpeed = 500f;

    private Rigidbody rb;
    private float moveInput;
    private float turnInput;

    private void Start()
    {
        rb = GetComponent<Rigidbody>();
    }

    private void Update()
    {
        moveInput = Input.GetAxis("Vertical");
        turnInput = Input.GetAxis("Horizontal");

        RotateWheels();
    }

    private void FixedUpdate()
    {
        Vector3 moveDirection = -transform.right * moveInput * acceleration * Time.fixedDeltaTime;
        rb.MovePosition(rb.position + moveDirection);

        Quaternion turnOffset = Quaternion.Euler(Vector3.up * turnInput * turnSpeed * Time.fixedDeltaTime);
        rb.MoveRotation(rb.rotation * turnOffset);
    }

    private void RotateWheels()
    {
        if (moveInput == 0f) return;

        float rotationAmount = Mathf.Sign(moveInput) * wheelRotationSpeed * Time.deltaTime;

        frontWheel.Rotate(Vector3.forward, rotationAmount);
        rearWheel.Rotate(Vector3.forward, rotationAmount);
    }

    private void OnDrawGizmos()
    {
        if (frontWheel != null)
        {
            Gizmos.color = Color.red;
            Gizmos.DrawLine(frontWheel.position, frontWheel.position + frontWheel.right * 0.5f);
        }

        if (rearWheel != null)
        {
            Gizmos.color = Color.blue;
            Gizmos.DrawLine(rearWheel.position, rearWheel.position + rearWheel.right * 0.5f);
        }
    }
}