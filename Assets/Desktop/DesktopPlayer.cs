using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(CharacterController))]
public sealed class DesktopPlayer : MonoBehaviour
{
    [SerializeField] Camera view;
    [SerializeField] float moveSpeed = 2.8f;
    [SerializeField] float lookSensitivity = 0.12f;

    CharacterController controller;
    InputActionMap controls;
    InputAction move;
    InputAction look;
    InputAction toggleMode;
    InputAction point;
    InputAction scroll;
    InputAction click;
    InputAction escape;
    InputAction use;
    float pitch;
    float verticalSpeed;

    public Camera View => view;
    public bool SelectPressed { get; private set; }
    public bool UsePressed { get; private set; }
    public bool CancelPressed { get; private set; }
    public bool IsLookMode { get; private set; }
    public bool PointerInView => Application.isFocused && Mouse.current != null && view.pixelRect.Contains(PointerPosition);
    public Vector2 PointerPosition => point.ReadValue<Vector2>();
    public float ScrollDelta => scroll.ReadValue<Vector2>().y;

    void Awake()
    {
        controller = GetComponent<CharacterController>();
        controls = new InputActionMap("Desktop");
        move = controls.AddAction("Move", expectedControlLayout: "Vector2");
        move.AddCompositeBinding("2DVector")
            .With("Up", "<Keyboard>/w").With("Down", "<Keyboard>/s")
            .With("Left", "<Keyboard>/a").With("Right", "<Keyboard>/d");
        look = controls.AddAction("Look", InputActionType.PassThrough, "<Mouse>/delta");
        toggleMode = controls.AddAction("Toggle Look Mode", InputActionType.Button, "<Keyboard>/tab");
        point = controls.AddAction("Point", binding: "<Mouse>/position");
        point.wantsInitialStateCheck = true;
        scroll = controls.AddAction("Scroll", InputActionType.PassThrough, "<Mouse>/scroll");
        click = controls.AddAction("Select", InputActionType.Button, "<Mouse>/leftButton");
        escape = controls.AddAction("Cancel Interaction", InputActionType.Button, "<Keyboard>/escape");
        use = controls.AddAction("Interact", InputActionType.Button, "<Keyboard>/e");
    }

    void OnEnable()
    {
        controls.Enable();
        EnterInteractionMode();
    }

    void OnDisable()
    {
        controls.Disable();
        SelectPressed = UsePressed = CancelPressed = false;
        EnterInteractionMode();
        verticalSpeed = 0f;
    }

    void OnDestroy()
    {
        controls.Dispose();
    }

    void Update()
    {
        SelectPressed = UsePressed = CancelPressed = false;
        if (!Application.isFocused)
            return;

        if (PizzeriaPanels.IsModalOpen)
        {
            if (escape.WasPressedThisFrame())
                PizzeriaPanels.CloseDesktopRecipe();
            return;
        }

        CancelPressed = escape.WasPressedThisFrame();
        bool switching = false;
        if (CancelPressed && IsLookMode)
        {
            EnterInteractionMode();
            switching = true;
        }
        else if (toggleMode.WasPressedThisFrame() && Mouse.current != null)
        {
            IsLookMode = !IsLookMode;
            ApplyCursorMode();
            switching = true;
        }

        if (IsLookMode && !switching && Cursor.lockState == CursorLockMode.Locked)
        {
            var delta = look.ReadValue<Vector2>() * lookSensitivity;
            transform.Rotate(0f, delta.x, 0f);
            pitch = Mathf.Clamp(pitch - delta.y, -85f, 85f);
            view.transform.localRotation = Quaternion.Euler(pitch, 0f, 0f);
        }

        var input = move.ReadValue<Vector2>();
        var horizontal = transform.right * input.x + transform.forward * input.y;
        verticalSpeed = controller.isGrounded ? -2f : Mathf.Max(-30f, verticalSpeed + Physics.gravity.y * Time.deltaTime);
        controller.Move((horizontal * moveSpeed + Vector3.up * verticalSpeed) * Time.deltaTime);

        bool canPoint = !IsLookMode && !switching && !CancelPressed && PointerInView;
        SelectPressed = canPoint && click.WasPressedThisFrame();
        UsePressed = canPoint && use.WasPressedThisFrame();
    }

    public void EnterInteractionMode()
    {
        IsLookMode = false;
        ApplyCursorMode();
    }

    void OnApplicationFocus(bool focused)
    {
        if (isActiveAndEnabled)
            ApplyCursorMode();
    }

    void ApplyCursorMode()
    {
        bool capture = IsLookMode && Application.isFocused;
        Cursor.lockState = capture ? CursorLockMode.Locked : CursorLockMode.None;
        Cursor.visible = !capture;
    }

    void OnGUI()
    {
        if (PizzeriaPanels.IsModalOpen)
            return;

        const float width = 240f;
        var rect = new Rect(12f, Screen.height - 38f, width, 26f);
        GUI.Box(rect, GUIContent.none);
        rect.x += 8f;
        GUI.Label(rect, IsLookMode ? "Look Mode · Tab: Interact" : "Interaction Mode · Tab: Look");
    }
}
