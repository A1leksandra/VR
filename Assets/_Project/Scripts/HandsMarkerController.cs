using UnityEngine;

namespace CPRTrainer
{
    /// <summary>
    /// Керування умовними «руками рятувальника» з клавіатури.
    /// Стрілки — рух по підлозі (X/Z), R/F або PageUp/PageDown — вгору/вниз.
    /// Rigidbody кінематичний: гравітація на нього не діє, але він викликає
    /// OnTriggerEnter у зоні на грудях манекена (HandPlacementZone).
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    public class HandsMarkerController : MonoBehaviour
    {
        [Tooltip("Швидкість руху, м/с (невелика — для точного позиціювання)")]
        [SerializeField] private float moveSpeed = 0.4f;

        [Header("Межі руху (світові координати)")]
        [SerializeField] private Vector3 minBounds = new Vector3(-3.8f, 0.05f, -2.8f);
        [SerializeField] private Vector3 maxBounds = new Vector3(3.8f, 2.5f, 2.8f);

        private Rigidbody body;
        private Vector3 input;

        private void Awake()
        {
            body = GetComponent<Rigidbody>();
            body.isKinematic = true;   // рухаємо скриптом, а не силами фізики
            body.useGravity = false;
            body.interpolation = RigidbodyInterpolation.Interpolate; // плавність між кроками фізики
        }

        // Ввід читаємо в Update (кожен кадр)...
        private void Update()
        {
            input = Vector3.zero;

            if (Input.GetKey(KeyCode.UpArrow)) input.z += 1f;
            if (Input.GetKey(KeyCode.DownArrow)) input.z -= 1f;
            if (Input.GetKey(KeyCode.RightArrow)) input.x += 1f;
            if (Input.GetKey(KeyCode.LeftArrow)) input.x -= 1f;
            if (Input.GetKey(KeyCode.R) || Input.GetKey(KeyCode.PageUp)) input.y += 1f;
            if (Input.GetKey(KeyCode.F) || Input.GetKey(KeyCode.PageDown)) input.y -= 1f;

            if (input.sqrMagnitude > 1f)
            {
                input.Normalize();
            }
        }

        // ...а переміщуємо тіло у FixedUpdate (крок фізики).
        // MovePosition для кінематичного тіла коректно обробляє тригери.
        private void FixedUpdate()
        {
            Vector3 target = body.position + input * moveSpeed * Time.fixedDeltaTime;

            target.x = Mathf.Clamp(target.x, minBounds.x, maxBounds.x);
            target.y = Mathf.Clamp(target.y, minBounds.y, maxBounds.y);
            target.z = Mathf.Clamp(target.z, minBounds.z, maxBounds.z);

            body.MovePosition(target);
        }
    }
}
