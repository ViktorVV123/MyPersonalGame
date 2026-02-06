using UnityEngine;

public class CameraFollow : MonoBehaviour
{
    public Transform player; // Игрок, за которым следует камера
    public Vector3 offset = new Vector3(0, 5, -10); // Смещение камеры

    void LateUpdate()
    {
        if (player != null)
        {
            transform.position = player.position + offset;
        }
    }
}