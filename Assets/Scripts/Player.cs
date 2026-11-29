
using UnityEngine;
using UnityEngine.InputSystem;
using TMPro;


public class Player : MonoBehaviour
{
    [Header("Player Attributes")]
    public float playerSpeed = 5.0f;
    public float jumpHeight = 1.5f;
    public float gravityValue = -9.81f;
    public float rotationSpeed = 1f;
    public float playerDamage = 10f;
    public Transform cameraTransform;
    private float tiltRotation;
    private CharacterController controller;
    private Vector3 playerVelocity;
    private bool groundedPlayer;
    private float pushPower = 1;
    //public TMP_Text objectiveText, crosshair;


    [Header("Input Actions")]
    public InputActionReference moveAction;
    public InputActionReference jumpAction;
    public InputActionReference lookAction;
    public InputActionReference attackAction;


    public AudioSource audioSource;
    public bool FirstPerson { get; set; }
    public bool ChangingCharacter { get; set; }


    private void OnEnable()
    {
        moveAction.action.Enable();
        jumpAction.action.Enable();
        lookAction.action.Enable();
        attackAction.action.Enable();
    }

    private void OnDisable()
    {
        moveAction.action.Disable();
        jumpAction.action.Disable();
        lookAction.action.Disable();
        attackAction.action.Disable();

    }


    void Start()
    {
        controller = GetComponent<CharacterController>();

        //sloppy way to lock cursor
        Cursor.lockState = CursorLockMode.Locked;
        //objectiveText.enabled = true;

        audioSource = GetComponent<AudioSource>();
    }
    void Update()
    {
        if (!ChangingCharacter && GameManager.Gary && GameManager.Gary.currentState == GameState.Playing)
        {
            movement();
        }
       // else if(crosshair != null) crosshair.enabled = false;


    }
    void OnControllerColliderHit(ControllerColliderHit hit)
    {
        Rigidbody body = hit.collider.attachedRigidbody;

        // no rigidbody
        if (body == null || body.isKinematic)
        {
            return;
        }

        // We dont want to push objects below us
        if (hit.moveDirection.y < -0.3)
        {
            return;
        }

        // Calculate push direction from move direction,
        // we only push objects to the sides never up and down
        Vector3 pushDir = new Vector3(hit.moveDirection.x, 0, hit.moveDirection.z);

        // If you know how fast your character is trying to move,
        // then you can also multiply the push velocity by that.

        // Apply the push
        body.linearVelocity = pushDir * pushPower;
    }

    public void movement()
    {
        groundedPlayer = controller.isGrounded;

        if (groundedPlayer)
        {
            // Slight downward velocity to keep grounded stable
            if (playerVelocity.y < -2f) playerVelocity.y = -2f;
        }
        // read rotation input
        Vector2 look = lookAction.action.ReadValue<Vector2>();
        float lookScale = FirstPerson && lookAction.action.activeControl?.device is Mouse
            ? 0.11f
            : rotationSpeed * Time.deltaTime;

        //rotate body around y axis
        transform.Rotate(Vector3.up, look.x * lookScale);


        // rotate camera
        //cameraTransform.Rotate(Vector3.right, look.y * rotationSpeed * Time.deltaTime);
        tiltRotation -= look.y * lookScale;
        float pitchLimit = FirstPerson ? 85f : 90f;
        tiltRotation = Mathf.Clamp(tiltRotation, -pitchLimit, pitchLimit);
        cameraTransform.localEulerAngles = new Vector3(tiltRotation, 0, 0);
        // Read input
        Vector2 input = moveAction.action.ReadValue<Vector2>();

        //Vector3 move = new Vector3(input.x, 0, input.y);

        Vector3 move = (transform.right * input.x) + (transform.forward * input.y);
        move = Vector3.ClampMagnitude(move, 1f);

       // if (move != Vector3.zero) transform.forward = move;

        // Jump using WasPressedThisFrame()
        if (groundedPlayer && jumpAction.action.WasPressedThisFrame())
        {
            playerVelocity.y = Mathf.Sqrt(jumpHeight * -2f * gravityValue);
        }

        // Apply gravity
        playerVelocity.y += gravityValue * Time.deltaTime;

        // Move
        Vector3 finalMove = move * playerSpeed + Vector3.up * playerVelocity.y;
        controller.Move(finalMove * Time.deltaTime);

    }

    public void AddRecoil(float degrees)
    {
        tiltRotation = Mathf.Clamp(tiltRotation - degrees, FirstPerson ? -85f : -90f, FirstPerson ? 85f : 90f);
        cameraTransform.localEulerAngles = new Vector3(tiltRotation, 0, 0);
        transform.Rotate(Vector3.up, Random.Range(-0.25f, 0.25f) * degrees);
    }

    public void MoveToCharacter(Vector3 position, Quaternion rotation)
    {
        controller.enabled = false;
        transform.SetPositionAndRotation(position, rotation);
        controller.enabled = true;
        playerVelocity = Vector3.zero;
        tiltRotation = 0f;
        cameraTransform.localRotation = Quaternion.identity;
    }
}
