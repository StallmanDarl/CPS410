using UnityEngine;

public class HoverInPlace : MonoBehaviour
{
    [Header("Hover Settings")]
    [Tooltip("How fast the object oscillates up and down.")]
    public float speed = 2.0f;

    [Tooltip("How high and low the object moves from its starting point.")]
    public float amplitude = 0.5f;

    [Header("Optional Rotation")]
    [Tooltip("How fast the object spins around its vertical axis.")]
    public float rotationSpeed = 0.0f;

    [Tooltip("Which direction the object rotates in.")]
    public Vector3 rotationDirection = Vector3.left;

    // Stores the initial position where the object is placed or instantiated
    private Vector3 startPosition;

    void Start()
    {
        // Capture the original placement position
        startPosition = transform.position;
    }

    void Update()
    {
        // Calculate the new Y position a smooth Sine wave relative to the starting Y
        float newY = startPosition.y + (Mathf.Sin(Time.time * speed) * amplitude);

        // Update the position while locking X and Y to their original coordinates
        transform.position = new Vector3(startPosition.x, newY, startPosition.z);

        // Optional: Spin the object if rotationSpeed is greater than 0
        if (rotationSpeed > 0)
        {
            transform.Rotate(rotationDirection, rotationSpeed * Time.deltaTime);
        }
    }
}
