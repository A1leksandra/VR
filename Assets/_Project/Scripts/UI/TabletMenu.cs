using UnityEngine;

namespace CPRTrainer
{
    /// <summary>
    /// Планшет інструктора (World-Space Canvas), який відкривається за кнопкою меню контролера.
    /// Під час відкриття ставиться перед користувачем на відстані Distance і повертається до нього,
    /// а далі нерухомо висить у світі — тож до нього можна дотягнутися пальцем (Poke).
    /// </summary>
    public class TabletMenu : MonoBehaviour
    {
        [Tooltip("Вміст планшета (об'єкт із Canvas). Вимикається, коли планшет закрито")]
        [SerializeField] private GameObject content;

        [Tooltip("Голова користувача (CenterEyeAnchor). Якщо порожньо — береться Camera.main")]
        [SerializeField] private Transform head;

        [Tooltip("Кнопка відкриття/закриття: Start — кнопка меню на лівому контролері")]
        [SerializeField] private OVRInput.Button toggleButton = OVRInput.Button.Start;

        [Tooltip("Запасна кнопка: Two — B на правому контролері (у симуляторі клавіша N)")]
        [SerializeField] private OVRInput.Button alternativeButton = OVRInput.Button.Two;

        [Tooltip("Клавіша для перевірки в редакторі без симулятора")]
        [SerializeField] private KeyCode editorKey = KeyCode.Tab;

        [Tooltip("Наскільки нижче рівня очей розташувати планшет, м")]
        [SerializeField] private float heightBelowEyes = 0.2f;

        [SerializeField] private bool openOnStart = true;

        public float Distance { get; set; } = 0.5f;

        public bool IsOpen => content != null && content.activeSelf;

        private void Start()
        {
            if (content == null)
            {
                Debug.LogWarning("[Tablet] Не вказано Content — планшет не працюватиме.");
                return;
            }

            if (openOnStart)
            {
                Open();
            }
            else
            {
                content.SetActive(false);
            }
        }

        private void Update()
        {
            if (OVRInput.GetDown(toggleButton) || OVRInput.GetDown(alternativeButton) || Input.GetKeyDown(editorKey))
            {
                Toggle();
            }
        }

        public void Toggle()
        {
            if (IsOpen)
            {
                Close();
            }
            else
            {
                Open();
            }
        }

        public void Open()
        {
            PlaceInFrontOfUser();
            content.SetActive(true);
            Debug.Log("[Tablet] Планшет відкрито");
        }

        public void Close()
        {
            content.SetActive(false);
            Debug.Log("[Tablet] Планшет закрито");
        }

        // Ставимо планшет перед обличчям: напрям погляду беремо лише по горизонталі,
        // щоб планшет не опинявся на стелі чи підлозі, якщо користувач дивиться вгору/вниз.
        public void PlaceInFrontOfUser()
        {
            Transform viewer = head != null ? head : (Camera.main != null ? Camera.main.transform : null);
            if (viewer == null)
            {
                return;
            }

            Vector3 forward = Vector3.ProjectOnPlane(viewer.forward, Vector3.up);
            if (forward.sqrMagnitude < 0.0001f)
            {
                forward = Vector3.ProjectOnPlane(viewer.up, Vector3.up); // дивиться строго вниз
            }
            forward.Normalize();

            transform.position = viewer.position + forward * Distance + Vector3.down * heightBelowEyes;
            // Canvas «дивиться» вздовж своєї осі Z від користувача — тоді текст читається правильно.
            transform.rotation = Quaternion.LookRotation(forward, Vector3.up);
        }
    }
}
