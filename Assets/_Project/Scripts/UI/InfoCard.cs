using System.Collections.Generic;
using Oculus.Interaction;
using UnityEngine;

namespace CPRTrainer
{
    /// <summary>
    /// Спливаюча інформаційна картка над 3D-об'єктом (AED, аптечка, манекен).
    /// Слухає стани інтерактаблів Interaction SDK цього об'єкта: картка з'являється,
    /// коли на об'єкт наведено промінь (Hover) або його взято/виділено (Select).
    /// Картка — окремий World-Space Canvas: летить над об'єктом і завжди повернута до користувача.
    /// </summary>
    public class InfoCard : MonoBehaviour
    {
        [Tooltip("Об'єкт, над яким показується картка")]
        [SerializeField] private Transform target;

        [Tooltip("Об'єкти з інтерактаблами: ISDK_DistanceHandGrabInteraction, ISDK_HandGrabInteraction або RayInteractable. " +
                 "Враховуються всі інтерактабли на кожному з цих об'єктів")]
        [SerializeField, Interface(typeof(IInteractableView))]
        private List<Object> interactables = new List<Object>();

        [Tooltip("Вміст картки (дочірній об'єкт), який вмикається/вимикається")]
        [SerializeField] private GameObject content;

        [Tooltip("Висота картки над центром об'єкта, м")]
        [SerializeField] private float heightOffset = 0.3f;

        [Tooltip("Затримка перед зникненням, с — щоб картка не блимала, коли промінь ковзає краєм")]
        [SerializeField] private float hideDelay = 0.4f;

        private readonly List<IInteractableView> views = new List<IInteractableView>();
        private Transform viewer;
        private float hideAt = -1f;

        private void Awake()
        {
            // На одному об'єкті ISDK зазвичай кілька інтерактаблів: напр. DistanceHandGrabInteractable
            // (для рук) і DistanceGrabInteractable (для контролерів). Беремо всі з цього GameObject,
            // інакше картка реагувала б лише на один тип взаємодії.
            foreach (Object item in interactables)
            {
                if (item is Component component)
                {
                    foreach (IInteractableView view in component.GetComponents<IInteractableView>())
                    {
                        if (!views.Contains(view))
                        {
                            views.Add(view);
                        }
                    }
                }
                else if (item is IInteractableView directView && !views.Contains(directView))
                {
                    views.Add(directView);
                }
            }

            if (views.Count == 0)
            {
                Debug.LogWarning($"[InfoCard] {name}: не вказано жодного інтерактабла — картка не з'являтиметься.");
            }

            content.SetActive(false);
        }

        private void OnEnable()
        {
            foreach (IInteractableView view in views)
            {
                view.WhenStateChanged += HandleStateChanged;
            }
        }

        private void OnDisable()
        {
            foreach (IInteractableView view in views)
            {
                view.WhenStateChanged -= HandleStateChanged;
            }
        }

        private void HandleStateChanged(InteractableStateChangeArgs args)
        {
            if (IsAnyActive())
            {
                hideAt = -1f;
                if (!content.activeSelf)
                {
                    content.SetActive(true);
                    Debug.Log($"[InfoCard] Показано картку «{target.name}»");
                }
            }
            else if (content.activeSelf)
            {
                hideAt = Time.time + hideDelay;
            }
        }

        private bool IsAnyActive()
        {
            foreach (IInteractableView view in views)
            {
                if (view.State == InteractableState.Hover || view.State == InteractableState.Select)
                {
                    return true;
                }
            }
            return false;
        }

        private void LateUpdate()
        {
            if (hideAt > 0f && Time.time >= hideAt)
            {
                hideAt = -1f;
                content.SetActive(false);
            }

            if (!content.activeSelf || target == null)
            {
                return;
            }

            if (viewer == null && Camera.main != null)
            {
                viewer = Camera.main.transform;
            }

            transform.position = target.position + Vector3.up * heightOffset;
            if (viewer != null)
            {
                // Повертаємо лише навколо вертикалі, щоб картка не «лягала», коли дивимось згори.
                Vector3 away = Vector3.ProjectOnPlane(transform.position - viewer.position, Vector3.up);
                if (away.sqrMagnitude > 0.0001f)
                {
                    transform.rotation = Quaternion.LookRotation(away, Vector3.up);
                }
            }
        }
    }
}
