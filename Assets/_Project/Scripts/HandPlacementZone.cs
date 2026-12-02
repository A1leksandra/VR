using UnityEngine;
using UnityEngine.Events;

namespace CPRTrainer
{
    /// <summary>
    /// Зона правильного положення рук на грудній клітці манекена
    /// (нижня третина грудини). Працює як тригер: OnTriggerEnter / OnTriggerExit.
    /// Червона — рук немає, зелена — руки в зоні.
    /// Якщо руки втримуються в зоні holdTimeToConfirm секунд — «готовий до компресій».
    /// У ЛР4 сюди замість HandsMarker «заходитимуть» справжні руки з Hand Tracking.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public class HandPlacementZone : MonoBehaviour
    {
        [Tooltip("Тег об'єкта-рук (створіть у Project Settings → Tags and Layers)")]
        [SerializeField] private string handsTag = "Hands";

        [SerializeField] private Color idleColor = new Color(1f, 0.25f, 0.25f, 0.35f);
        [SerializeField] private Color correctColor = new Color(0.25f, 1f, 0.35f, 0.5f);

        [Tooltip("Скільки секунд треба втримати руки в зоні для підтвердження")]
        [SerializeField] private float holdTimeToConfirm = 2f;

        [Header("Події (знадобляться в ЛР3–4)")]
        public UnityEvent onHandsPlaced;
        public UnityEvent onHandsRemoved;
        public UnityEvent onHoldConfirmed;

        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

        private Renderer zoneRenderer;
        private MaterialPropertyBlock propertyBlock;
        private int handsInside;   // лічильник: у зоні може бути кілька колайдерів рук
        private float holdTimer;
        private bool holdConfirmed;

        public bool HandsInZone => handsInside > 0;

        // Під час додавання компонента одразу робимо колайдер тригером.
        private void Reset()
        {
            GetComponent<Collider>().isTrigger = true;
        }

        private void Awake()
        {
            Collider zoneCollider = GetComponent<Collider>();
            if (!zoneCollider.isTrigger)
            {
                Debug.LogWarning($"[HandZone] Колайдер {name} не був тригером — вмикаю Is Trigger.");
                zoneCollider.isTrigger = true;
            }

            zoneRenderer = GetComponent<Renderer>();
            propertyBlock = new MaterialPropertyBlock();
            SetZoneColor(idleColor);
        }

        // Щось увійшло в тригер. Тригер спрацьовує, лише якщо хоча б
        // в одного з об'єктів є Rigidbody (у HandsMarker — кінематичний).
        private void OnTriggerEnter(Collider other)
        {
            if (!other.CompareTag(handsTag))
            {
                return;
            }

            handsInside++;
            if (handsInside == 1)
            {
                holdTimer = 0f;
                holdConfirmed = false;
                SetZoneColor(correctColor);
                Debug.Log("[HandZone] Руки в правильному положенні (нижня третина грудини)");
                onHandsPlaced?.Invoke();
            }
        }

        private void OnTriggerExit(Collider other)
        {
            if (!other.CompareTag(handsTag))
            {
                return;
            }

            handsInside = Mathf.Max(0, handsInside - 1);
            if (handsInside == 0)
            {
                SetZoneColor(idleColor);
                Debug.Log("[HandZone] Руки поза зоною — змістіть їх на центр грудної клітки");
                onHandsRemoved?.Invoke();
            }
        }

        private void Update()
        {
            if (!HandsInZone || holdConfirmed)
            {
                return;
            }

            holdTimer += Time.deltaTime;
            if (holdTimer >= holdTimeToConfirm)
            {
                holdConfirmed = true;
                Debug.Log($"[HandZone] Положення рук утримано {holdTimeToConfirm:F0} с — можна починати компресії");
                onHoldConfirmed?.Invoke();
            }
        }

        private void SetZoneColor(Color color)
        {
            if (zoneRenderer == null)
            {
                return;
            }

            propertyBlock.SetColor(BaseColorId, color);
            zoneRenderer.SetPropertyBlock(propertyBlock);
        }
    }
}
