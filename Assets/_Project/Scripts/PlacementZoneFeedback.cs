using Oculus.Interaction;
using UnityEngine;
using UnityEngine.Events;

namespace CPRTrainer
{
    /// <summary>
    /// Візуальний фідбек зони встановлення предмета (Snap Zone з Interaction SDK).
    /// Слухає стан SnapInteractable і перефарбовує маркер на підлозі:
    ///   червоний — зона порожня,
    ///   жовтий   — предмет у руці й наведений на зону (після відпускання він «примагнититься»),
    ///   зелений  — предмет встановлено.
    /// Сценарій ЛР2: AED треба поставити на підлогу поруч із головою пацієнта.
    /// </summary>
    public class PlacementZoneFeedback : MonoBehaviour
    {
        [Tooltip("Snap Interactable цієї зони (зазвичай на цьому ж об'єкті)")]
        [SerializeField] private SnapInteractable zone;

        [Tooltip("Напівпрозорий маркер на підлозі, який змінює колір")]
        [SerializeField] private Renderer marker;

        [Tooltip("Назва предмета для повідомлень у Console")]
        [SerializeField] private string itemLabel = "AED";

        [SerializeField] private Color emptyColor = new Color(1f, 0.25f, 0.25f, 0.35f);
        [SerializeField] private Color hoverColor = new Color(1f, 0.85f, 0.2f, 0.45f);
        [SerializeField] private Color placedColor = new Color(0.25f, 1f, 0.35f, 0.5f);

        [Header("Події (знадобляться у візарді ЛР3)")]
        public UnityEvent onPlaced;
        public UnityEvent onRemoved;

        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

        private MaterialPropertyBlock propertyBlock;

        public bool IsOccupied { get; private set; }

        // Під час додавання компонента підхоплюємо SnapInteractable з цього об'єкта.
        private void Reset()
        {
            zone = GetComponent<SnapInteractable>();
            marker = GetComponentInChildren<Renderer>();
        }

        private void Awake()
        {
            propertyBlock = new MaterialPropertyBlock();
            if (zone == null)
            {
                zone = GetComponent<SnapInteractable>();
            }
        }

        private void OnEnable()
        {
            if (zone == null)
            {
                Debug.LogWarning($"[PlacementZone] На {name} не вказано Snap Interactable — фідбек вимкнено.");
                return;
            }

            zone.WhenStateChanged += HandleStateChanged;
            ApplyState(zone.State);
        }

        private void OnDisable()
        {
            if (zone != null)
            {
                zone.WhenStateChanged -= HandleStateChanged;
            }
        }

        // Interaction SDK повідомляє про зміну стану зони:
        // Normal → Hover (предмет наведено) → Select (предмет зафіксовано).
        private void HandleStateChanged(InteractableStateChangeArgs args)
        {
            ApplyState(args.NewState);
        }

        private void ApplyState(InteractableState state)
        {
            bool occupied = state == InteractableState.Select;

            switch (state)
            {
                case InteractableState.Select:
                    SetMarkerColor(placedColor);
                    break;
                case InteractableState.Hover:
                    SetMarkerColor(hoverColor);
                    break;
                default:
                    SetMarkerColor(emptyColor);
                    break;
            }

            if (occupied == IsOccupied)
            {
                return;
            }

            IsOccupied = occupied;
            if (occupied)
            {
                Debug.Log($"[PlacementZone] {itemLabel} встановлено поруч із пацієнтом");
                onPlaced?.Invoke();
            }
            else
            {
                Debug.Log($"[PlacementZone] {itemLabel} забрано із зони");
                onRemoved?.Invoke();
            }
        }

        private void SetMarkerColor(Color color)
        {
            if (marker == null)
            {
                return;
            }

            propertyBlock.SetColor(BaseColorId, color);
            marker.SetPropertyBlock(propertyBlock);
        }
    }
}
