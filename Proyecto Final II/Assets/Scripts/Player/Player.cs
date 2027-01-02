using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.XR;

/// <summary>
/// Google Cardboard player.
/// Editor:  mouse = look, WASD / arrows = move, Esc = free cursor, click = lock it again.
/// Android: the headset rotates the camera. Looking down at the ground walks forward.
/// </summary>
[RequireComponent(typeof(CharacterController))]
public class CardboardPlayer : MonoBehaviour {
  [Header("References")]
  [SerializeField] private Transform head;   // the Main Camera (child of this object)

  [Header("Movement")]
  [SerializeField] private float moveSpeed = 2f;
  [SerializeField] private float gravity = -9.81f;

  [Header("Look down to walk")]
  [Tooltip("Degrees below the horizon at which walking starts")]
  [SerializeField, Range(10f, 80f)] private float walkAngle = 30f;
  [Tooltip("Walking stops this many degrees above the start angle, to avoid stutter")]
  [SerializeField, Range(0f, 10f)] private float hysteresis = 3f;

  [Header("Editor only")]
  [SerializeField] private float mouseSensitivity = 0.1f;

  private CharacterController controller;
  private float verticalVelocity;
  private bool gazeWalking;

  #if UNITY_EDITOR
    private float yaw;
    private float pitch;
  #endif

  private void Awake() {
    controller = GetComponent<CharacterController>();
    if (head == null) head = Camera.main.transform;
  }

  private void Start() {
    #if UNITY_EDITOR
      // Stop head tracking from overwriting the mouse rotation
      var driver = head.GetComponent<TrackedPoseDriver>();
      if (driver != null) driver.enabled = false;

      yaw = transform.eulerAngles.y;
      LockCursor(true);
    #else
      Screen.sleepTimeout = SleepTimeout.NeverSleep;
    #endif
  }

  private void Update() {
    #if UNITY_EDITOR
      EditorLook();
    #endif
    Move();
  }

  private void Move() {
    // Horizontal heading of the head. Adding the up vector keeps it
    // stable even when looking straight down or up.
    Vector3 f = head.forward;
    Vector3 reference = f.y < 0f ? f + head.up : f - head.up;
    Vector3 forward = Vector3.ProjectOnPlane(reference, Vector3.up).normalized;
    Vector3 right = Vector3.Cross(Vector3.up, forward);

    // Positive value = looking below the horizon
    float lookDown = Mathf.Asin(Mathf.Clamp(-f.y, -1f, 1f)) * Mathf.Rad2Deg;
    float threshold = gazeWalking ? walkAngle - hysteresis : walkAngle;
    gazeWalking = lookDown > threshold;

    Vector3 direction = gazeWalking ? forward : Vector3.zero;

    #if UNITY_EDITOR
      Keyboard kb = Keyboard.current;
      if (kb != null) {
        if (kb.wKey.isPressed || kb.upArrowKey.isPressed) direction += forward;
        if (kb.sKey.isPressed || kb.downArrowKey.isPressed) direction -= forward;
        if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) direction += right;
        if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) direction -= right;
      }
    #endif

    direction = Vector3.ClampMagnitude(direction, 1f);

    if (controller.isGrounded && verticalVelocity < 0f) verticalVelocity = -2f;
    verticalVelocity += gravity * Time.deltaTime;

    Vector3 velocity = direction * moveSpeed + Vector3.up * verticalVelocity;
    controller.Move(velocity * Time.deltaTime);
  }

  #if UNITY_EDITOR
    private void EditorLook() {
      Keyboard kb = Keyboard.current;
      Mouse mouse = Mouse.current;

      if (kb != null && kb.escapeKey.wasPressedThisFrame) LockCursor(false);
      if (mouse == null) return;
      if (mouse.leftButton.wasPressedThisFrame) LockCursor(true);
      if (Cursor.lockState != CursorLockMode.Locked) return;

      Vector2 delta = mouse.delta.ReadValue() * mouseSensitivity;
      yaw += delta.x;
      pitch = Mathf.Clamp(pitch - delta.y, -85f, 85f);

      head.rotation = Quaternion.Euler(pitch, yaw, 0f);
    }

    private static void LockCursor(bool locked) {
      Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
      Cursor.visible = !locked;
    }
  #endif
}