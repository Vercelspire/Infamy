using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class FirstPersonCamera : MonoBehaviour
{
    [Header("Mouse Look")]
    [SerializeField] float mouseSensitivity = 200f;
    [SerializeField] Transform playerBody = null; // assign to parent/player in inspector (optional)
    [SerializeField] float minPitch = -90f;
    [SerializeField] float maxPitch = 90f;
    [SerializeField] bool lockCursor = true;

    [Header("Follow")]
    [Tooltip("Local offset from the playerBody where the camera should sit")]
    [SerializeField] Vector3 cameraLocalOffset = new Vector3(0f, 1.6f, 0f);

    float xRotation = 0f;

    void Start()
    {
        if (lockCursor)
        {
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }

    }

    void Update()
    {
        //cursor lock togle
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            lockCursor = !lockCursor;
            Cursor.lockState = lockCursor ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !lockCursor;
        }

        float mouseX = Input.GetAxis("Mouse X") * mouseSensitivity * Time.deltaTime;
        float mouseY = Input.GetAxis("Mouse Y") * mouseSensitivity * Time.deltaTime;

        xRotation -= mouseY;
        xRotation = Mathf.Clamp(xRotation, minPitch, maxPitch);

        transform.localRotation = Quaternion.Euler(xRotation, 0f, 0f);

        if (playerBody != null)
        {
            // rroate
            playerBody.Rotate(Vector3.up * mouseX, Space.World);
            // follow the player's position using the configured local offset
            transform.position = playerBody.TransformPoint(cameraLocalOffset);
        }
    }
}
