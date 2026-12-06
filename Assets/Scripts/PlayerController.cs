using UnityEngine;

// 一人称の移動・視点操作。WASD移動 / マウス視点 / Shiftでダッシュ / Spaceでジャンプ
[RequireComponent(typeof(CharacterController))]
public class PlayerController : MonoBehaviour
{
    public float walkSpeed = 5f;
    public float runSpeed = 9f;
    public float jumpHeight = 1.4f;
    public float gravity = -20f;
    public float mouseSensitivity = 2f;

    CharacterController cc;
    Transform cam;
    float pitch;
    float velY;
    Vector3 safePos;
    float safeTimer;
    const float fallLimit = -5f;

    void Start()
    {
        safePos = transform.position;
        cc = GetComponent<CharacterController>();
        cam = GetComponentInChildren<Camera>().transform;
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    void Update()
    {
        if (Input.GetKeyDown(KeyCode.Escape)) { Cursor.lockState = CursorLockMode.None; Cursor.visible = true; }
        if (Input.GetMouseButtonDown(0) && Cursor.lockState != CursorLockMode.Locked)
        { Cursor.lockState = CursorLockMode.Locked; Cursor.visible = false; }
        if (Cursor.lockState != CursorLockMode.Locked) return;

        transform.Rotate(0, Input.GetAxis("Mouse X") * mouseSensitivity, 0);
        pitch = Mathf.Clamp(pitch - Input.GetAxis("Mouse Y") * mouseSensitivity, -85f, 85f);
        cam.localEulerAngles = new Vector3(pitch, 0, 0);

        Vector3 input = new Vector3(Input.GetAxisRaw("Horizontal"), 0, Input.GetAxisRaw("Vertical")).normalized;
        float speed = Input.GetKey(KeyCode.LeftShift) ? runSpeed : walkSpeed;
        Vector3 move = transform.TransformDirection(input) * speed;

        if (cc.isGrounded && velY < 0) velY = -2f;
        if (cc.isGrounded && Input.GetButtonDown("Jump")) velY = Mathf.Sqrt(jumpHeight * -2f * gravity);
        velY += gravity * Time.deltaTime;
        move.y = velY;
        cc.Move(move * Time.deltaTime);

        // 接地中は一定間隔で安全位置を記録(0.5秒ごと)
        if (cc.isGrounded)
        {
            safeTimer += Time.deltaTime;
            if (safeTimer >= 0.5f) { safeTimer = 0; safePos = transform.position; }
        }
        else safeTimer = 0;

        // 落下したら最後の安全位置へ戻す
        if (transform.position.y < fallLimit) Respawn();
    }

    void Respawn()
    {
        cc.enabled = false;
        transform.position = safePos + Vector3.up * 0.5f;
        cc.enabled = true;
        velY = 0;
    }
}
