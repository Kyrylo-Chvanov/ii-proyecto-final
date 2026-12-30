using UnityEngine;
using UnityEngine.InputSystem;

[AddComponentMenu("#NVJOB/Tools/TDControl")]


///////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
///////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////


public class TDControl : MonoBehaviour
{
    ///////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////


    public bool onlyKeyboard;

    [Header("Rotation Settings")]
    public float rotationSpeed = 180;
    public Vector2 mouseVerticaleClamp = new Vector2(-20, 20);
    public float smoothMouse = 3;

    [Header("Lift Settings")]
    public bool liftOn = true;
    public Vector2 liftClamp = new Vector2(-20, 20);
    public float smoothLift = 0.5f;

    [Header("Camera Settings")]
    public Transform camTransform;
    public Vector2 camClamp = new Vector2(-20, 20);
    public float smoothCam = 0.5f;

    //--------------

    Transform tr;
    Vector3 rotationStart, positionStart, cameraStart, velocity, target;
    float mouseX, mouseY, upCh, upChCur, upChVel, camhVel;
    float camCh, camChCur;


    ///////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////


    void Awake()
    {
        //--------------

        tr = transform;
        rotationStart = tr.eulerAngles;
        positionStart = tr.position;
        cameraStart = camTransform.localPosition;

        //--------------
    }


    ///////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////


    void LateUpdate()
    {
        //--------------

        Rotation();
        CameraTransform();
        if (liftOn == true && onlyKeyboard == false) Lift();

        //--------------
    }


    ///////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////


    void Rotation()
    {
        //--------------

        if (onlyKeyboard == false)
        {
            if (Mouse.current != null)
            {
                Vector2 mouseDelta = Mouse.current.delta.ReadValue();
                if (Mathf.Abs(mouseDelta.x) + Mathf.Abs(mouseDelta.y) > 0)
                {
                    mouseX += rotationSpeed * 0.01f * mouseDelta.x * 0.3f;
                    mouseY -= rotationSpeed * 0.01f * mouseDelta.y * 0.3f;
                }
            }
        }
        else
        {
            float horizontal = GetHorizontalInput();
            float vertical = GetVerticalInput();
            mouseX += rotationSpeed * 0.01f * horizontal * 0.3f;
            mouseY += rotationSpeed * 0.01f * vertical * 0.3f;
        }

        mouseY = Mathf.Clamp(mouseY, mouseVerticaleClamp.x, mouseVerticaleClamp.y);
        tr.rotation = Quaternion.Slerp(tr.rotation, Quaternion.Euler(mouseY, mouseX + rotationStart.y, 0), smoothMouse * Time.deltaTime);

        //--------------
    }


    ///////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////


    void Lift()
    {
        //--------------

        upCh += GetVerticalInput() * 0.2f;
        upCh = Mathf.Clamp(upCh, liftClamp.x, liftClamp.y);
        upChCur = Mathf.SmoothDamp(upChCur, upCh, ref upChVel, smoothLift);
        tr.position = tr.TransformDirection(new Vector3(0, positionStart.y + upChCur, 0));

        //--------------
    }


    ///////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////


    void CameraTransform()
    {
        //--------------

        float scroll = Mouse.current != null ? Mouse.current.scroll.ReadValue().y : 0f;
        camCh += scroll * 0.5f;
        camCh = Mathf.Clamp(camCh, camClamp.x, camClamp.y);
        camChCur = Mathf.SmoothDamp(camChCur, camCh, ref camhVel, smoothCam);
        camTransform.localPosition = new Vector3(cameraStart.x, cameraStart.y, cameraStart.z + camChCur);

        //--------------
    }


    ///////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////


    float GetHorizontalInput()
    {
        if (Keyboard.current == null) return 0f;

        float value = 0f;
        if (Keyboard.current.aKey.isPressed || Keyboard.current.leftArrowKey.isPressed) value -= 1f;
        if (Keyboard.current.dKey.isPressed || Keyboard.current.rightArrowKey.isPressed) value += 1f;
        return value;
    }


    ///////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////


    float GetVerticalInput()
    {
        if (Keyboard.current == null) return 0f;

        float value = 0f;
        if (Keyboard.current.sKey.isPressed || Keyboard.current.downArrowKey.isPressed) value -= 1f;
        if (Keyboard.current.wKey.isPressed || Keyboard.current.upArrowKey.isPressed) value += 1f;
        return value;
    }


    ///////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
}