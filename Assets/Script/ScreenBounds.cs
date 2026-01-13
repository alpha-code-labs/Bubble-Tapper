using UnityEngine;

public class ScreenBounds : MonoBehaviour
{
    public GameObject leftWall;
    public GameObject rightWall;

    void Start()
    {
        Camera cam = Camera.main;
        Vector3 screenBottomLeft = cam.ScreenToWorldPoint(new Vector3(0, 0, cam.nearClipPlane));
        Vector3 screenTopRight = cam.ScreenToWorldPoint(new Vector3(Screen.width, Screen.height, cam.nearClipPlane));

        // Position walls
        leftWall.transform.position = new Vector3(screenBottomLeft.x - 0.5f, 0, 0);
        rightWall.transform.position = new Vector3(screenTopRight.x + 0.5f, 0, 0);

        // Scale walls to screen height
        BoxCollider2D leftCollider = leftWall.GetComponent<BoxCollider2D>();
        BoxCollider2D rightCollider = rightWall.GetComponent<BoxCollider2D>();

        float screenHeight = screenTopRight.y - screenBottomLeft.y;
        leftCollider.size = new Vector2(1f, screenHeight + 2f);
        rightCollider.size = new Vector2(1f, screenHeight + 2f);
    }
}