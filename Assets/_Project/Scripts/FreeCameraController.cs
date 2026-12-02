using UnityEngine;

namespace CPRTrainer
{
    /// <summary>
    /// Керування камерою з клавіатури та миші (стара система вводу Input).
    /// W/A/S/D — рух у горизонтальній площині, Q/E — вниз/вгору,
    /// утримання правої кнопки миші — огляд, Left Shift — прискорення.
    /// CharacterController не дає камері проходити крізь стіни та меблі.
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public class FreeCameraController : MonoBehaviour
    {
        [Header("Рух")]
        [Tooltip("Швидкість руху, м/с")]
        [SerializeField] private float moveSpeed = 2.5f;

        [Tooltip("У скільки разів швидше при затиснутому Shift")]
        [SerializeField] private float fastMultiplier = 2.5f;

        [Header("Огляд мишею")]
        [SerializeField] private float lookSensitivity = 2f;

        [Tooltip("Максимальний кут нахилу голови вгору/вниз, градуси")]
        [SerializeField] private float maxPitch = 80f;

        private CharacterController controller;
        private float yaw;   // поворот вліво-вправо (навколо осі Y)
        private float pitch; // нахил вгору-вниз (навколо осі X)

        // Викликається редактором, коли компонент щойно додано до об'єкта:
        // робимо колайдер камери компактним, щоб вона «пролазила» між меблями.
        private void Reset()
        {
            var cc = GetComponent<CharacterController>();
            cc.height = 0.5f;
            cc.radius = 0.2f;
            cc.center = Vector3.zero;
        }

        private void Awake()
        {
            controller = GetComponent<CharacterController>();
        }

        private void Start()
        {
            // Беремо початковий поворот камери, виставлений у сцені.
            Vector3 angles = transform.eulerAngles;
            yaw = angles.y;
            pitch = angles.x > 180f ? angles.x - 360f : angles.x;
        }

        private void Update()
        {
            HandleLook();
            HandleMove();
        }

        private void HandleLook()
        {
            if (Input.GetMouseButton(1)) // 1 = права кнопка миші
            {
                Cursor.lockState = CursorLockMode.Locked;
                Cursor.visible = false;

                yaw += Input.GetAxis("Mouse X") * lookSensitivity;
                pitch -= Input.GetAxis("Mouse Y") * lookSensitivity;
                pitch = Mathf.Clamp(pitch, -maxPitch, maxPitch);

                transform.rotation = Quaternion.Euler(pitch, yaw, 0f);
            }
            else
            {
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
            }
        }

        private void HandleMove()
        {
            // Читаємо саме W/A/S/D через GetKey, а не вісь "Horizontal",
            // бо стрілки зайняті керуванням HandsMarker.
            float forwardInput = 0f;
            float rightInput = 0f;
            float upInput = 0f;

            if (Input.GetKey(KeyCode.W)) forwardInput += 1f;
            if (Input.GetKey(KeyCode.S)) forwardInput -= 1f;
            if (Input.GetKey(KeyCode.D)) rightInput += 1f;
            if (Input.GetKey(KeyCode.A)) rightInput -= 1f;
            if (Input.GetKey(KeyCode.E)) upInput += 1f;
            if (Input.GetKey(KeyCode.Q)) upInput -= 1f;

            // Напрямки «вперед» і «вправо» проєктуємо на підлогу,
            // щоб нахил камери не змінював висоту під час ходьби.
            Vector3 forward = Vector3.ProjectOnPlane(transform.forward, Vector3.up).normalized;
            Vector3 right = Vector3.ProjectOnPlane(transform.right, Vector3.up).normalized;

            Vector3 direction = forward * forwardInput + right * rightInput + Vector3.up * upInput;
            if (direction.sqrMagnitude > 1f)
            {
                direction.Normalize(); // по діагоналі не рухаємось швидше
            }

            float speed = moveSpeed * (Input.GetKey(KeyCode.LeftShift) ? fastMultiplier : 1f);
            controller.Move(direction * speed * Time.deltaTime);
        }
    }
}
