using UnityEngine;

public class CameraController : MonoBehaviour
{
    public Transform target; // El objeto a seguir (Sphere)
    public Vector3 offset = new Vector3(0, 5, -7); // Distancia entre la cámara y la esfera
    public float smoothSpeed = 0.125f; // Suavizado del movimiento

    void LateUpdate()
    {
        if (target != null)
        {
            Vector3 desiredPosition = target.position + offset;
            Vector3 smoothedPosition = Vector3.Lerp(transform.position, desiredPosition, smoothSpeed);
            transform.position = smoothedPosition;

            transform.LookAt(target); // La cámara siempre apuntará hacia la esfera
        }
    }
}