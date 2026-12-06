using UnityEngine;

// 一人称の移動・視点操作。WASD移動 / マウス視点 / Shiftでダッシュ / Spaceでジャンプ / Escでメニュー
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
    public static bool InputLocked;   // 儀式中などの操作ロック
    public static float Shake;        // 画面の揺れ(0〜1)

    public static bool Paused => Cursor.lockState != CursorLockMode.Locked;

    // 門などでの瞬間移動。安全位置も更新して、落下時に元の場所へ戻らないようにする
    public void Teleport(Vector3 pos, float yaw)
    {
        cc.enabled = false;
        transform.position = pos;
        transform.rotation = Quaternion.Euler(0, yaw, 0);
        cc.enabled = true;
        safePos = pos; safeTimer = 0; velY = 0;
    }

    void LateUpdate()
    {
        if (cam) cam.localPosition = new Vector3(0, 1.6f, 0) + Random.insideUnitSphere * (Shake * 0.04f);
    }

    public static void SetPaused(bool paused)
    {
        Cursor.lockState = paused ? CursorLockMode.None : CursorLockMode.Locked;
        Cursor.visible = paused;
        Time.timeScale = paused ? 0f : 1f;
    }

    void Start()
    {
        safePos = transform.position;
        cc = GetComponent<CharacterController>();
        cam = GetComponentInChildren<Camera>().transform;
        SetPaused(false);
    }

    void Update()
    {
        if (Input.GetKeyDown(KeyCode.Escape)) SetPaused(!Paused);
        if (Paused || InputLocked) return;

        transform.Rotate(0, Input.GetAxis("Mouse X") * mouseSensitivity, 0);
        pitch = Mathf.Clamp(pitch - Input.GetAxis("Mouse Y") * mouseSensitivity, -85f, 85f);
        cam.localEulerAngles = new Vector3(pitch, 0, 0);

        bool inWater = transform.position.y < WaterInfo.Level - 0.3f;   // 足が水に浸かっている
        Vector3 input = new Vector3(Input.GetAxisRaw("Horizontal"), 0, Input.GetAxisRaw("Vertical")).normalized;
        float speed = Input.GetKey(KeyCode.LeftShift) ? runSpeed : walkSpeed;
        if (inWater) speed *= 0.5f;   // 川の中では遅くなる
        Vector3 move = transform.TransformDirection(input) * speed;

        if (cc.isGrounded && velY < 0) velY = -2f;
        if (cc.isGrounded && Input.GetButtonDown("Jump")) velY = Mathf.Sqrt(jumpHeight * (inWater ? 0.6f : 1f) * -2f * gravity);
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
        if (transform.position.y < safePos.y - 30f) Respawn();
    }

    void Respawn()
    {
        cc.enabled = false;
        transform.position = safePos + Vector3.up * 0.5f;
        cc.enabled = true;
        velY = 0;
    }
}
