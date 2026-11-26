using UnityEngine;

public class RotateObject : MonoBehaviour
{
    public float rotationSpeed = 1; // Speed of rotation

    void Update()
    {
        Rotate();
    }

    void Rotate()
    {
        if(Input.GetMouseButton(0))
        {
            // Get mouse movement
            float mouseX = Input.GetAxis("Mouse X") * rotationSpeed;
            float mouseY = Input.GetAxis("Mouse Y") * rotationSpeed;

            // Rotate around the world Y-axis (horizontal mouse movement)
            transform.Rotate(Vector3.up, -mouseX, Space.World);

            // Rotate around the camera's right axis (vertical mouse movement)
            Vector3 cameraRight = Camera.main.transform.right; // Get the camera's right axis
            transform.Rotate(cameraRight, mouseY, Space.World);
        }
    }
}
