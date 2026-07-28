// Created by Creatus
// Creatus Movement Pack - Script used to adapt camera view to an object and rotate around it on mouse pressed.
//https://linktr.ee/creatus.dev (this is not mandatory)

using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class Orbit : MonoBehaviour
{
    // The target the camera should follow
    public Transform target;

    // The offset from the target's position the camera should be
    public Vector3 offset;

    // The speed at which the camera should rotate around the target
    public float rotateSpeed = 5f;

    // The minimum and maximum mouse sensitivity values
    public float minMouseSensitivity = 30f;
    public float maxMouseSensitivity = 40f;

    // The current yaw angle of the camera
    float yaw = 0f;

    void Update()
    {
        // Calculate the distance of the camera from the target
        float distance = Vector3.Distance(transform.position, target.position);

        // Calculate the mouse sensitivity based on the distance of the camera from the target
        float mouseSensitivity = Mathf.Lerp(minMouseSensitivity, maxMouseSensitivity, distance / 10f);

        // Check if the right mouse button is pressed down
        if (Input.GetMouseButton(1))
        {
            // Rotate the camera smoothly around the target based on the mouse input and mouse sensitivity
            yaw = Mathf.Lerp(yaw, yaw + rotateSpeed * Input.GetAxis("Mouse X") * mouseSensitivity, Time.deltaTime);
        }

        // Set the camera's position to the target's position plus the offset, rotated around the target
        transform.position = target.position + Quaternion.Euler(0f, yaw, 0f) * offset;

        // Look at the target
        transform.LookAt(target);
    }
}
