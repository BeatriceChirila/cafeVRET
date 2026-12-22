using UnityEngine;

public class AvatarGaze : MonoBehaviour
{
    public Transform playerCamera; // Drag XR Origin's Main Camera here
    public float lookDistance = 5f;
    public float turnSpeed = 3f;

    void Update()
    {
        if (playerCamera == null) return;

        float dist = Vector3.Distance(transform.position, playerCamera.position);
        if (dist <= lookDistance)
        {
            Vector3 direction = playerCamera.position - transform.position;
            direction.y = 0; // Keep avatar upright (horizontal turn only)

            if (direction.sqrMagnitude > 0.01f)
            {
                Quaternion targetRot = Quaternion.LookRotation(direction);
                transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, Time.deltaTime * turnSpeed);
            }
        }
    }
}