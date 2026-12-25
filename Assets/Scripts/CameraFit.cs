using UnityEngine;

[RequireComponent(typeof(Camera))]
public class CameraFit : MonoBehaviour
{
    public float targetAspect = 16f / 9f;   // the shape you want everyone to see
    private Camera cam;

    void Start()
    {
        cam = GetComponent<Camera>();
        Apply();
    }

    void Update()
    {
        Apply();   // also reacts when the window is resized
    }

    void Apply()
    {
        float windowAspect = (float)Screen.width / Screen.height;
        float scale = windowAspect / targetAspect;

        if (scale < 1f)
        {
            // window is taller than the target: bars on top and bottom
            cam.rect = new Rect(0f, (1f - scale) / 2f, 1f, scale);
        }
        else
        {
            // window is wider than the target: bars on the left and right
            float w = 1f / scale;
            cam.rect = new Rect((1f - w) / 2f, 0f, w, 1f);
        }
    }
}