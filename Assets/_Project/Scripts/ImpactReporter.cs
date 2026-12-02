using System.Collections;
using UnityEngine;

namespace CPRTrainer
{
    /// <summary>
    /// Виявлення зіткнень через OnCollisionEnter.
    /// Коли предмет з Rigidbody вдаряється об щось достатньо сильно —
    /// пише повідомлення в Console і коротко «спалахує» кольором.
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    public class ImpactReporter : MonoBehaviour
    {
        [Tooltip("Мінімальна швидкість удару, м/с — слабші дотики ігноруються")]
        [SerializeField] private float minImpactSpeed = 0.5f;

        [SerializeField] private Color flashColor = Color.yellow;
        [SerializeField] private float flashDuration = 0.2f;

        [Tooltip("Тег підлоги (створіть його в Project Settings → Tags and Layers)")]
        [SerializeField] private string floorTag = "Floor";

        // Назва властивості кольору в шейдері URP Lit.
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

        private Renderer[] renderers;
        private MaterialPropertyBlock propertyBlock;
        private Coroutine flashRoutine;

        private void Awake()
        {
            renderers = GetComponentsInChildren<Renderer>();
            propertyBlock = new MaterialPropertyBlock();
        }

        // Викликається фізичним рушієм у момент першого контакту двох колайдерів
        // (хоча б в одного з них має бути не-кінематичний Rigidbody).
        private void OnCollisionEnter(Collision collision)
        {
            float impactSpeed = collision.relativeVelocity.magnitude;
            if (impactSpeed < minImpactSpeed)
            {
                return;
            }

            if (collision.gameObject.CompareTag(floorTag))
            {
                Debug.Log($"[Impact] {name} впав на підлогу (швидкість удару {impactSpeed:F1} м/с)");
            }
            else
            {
                Debug.Log($"[Impact] {name} вдарився об {collision.gameObject.name} ({impactSpeed:F1} м/с)");
            }

            if (flashRoutine != null)
            {
                StopCoroutine(flashRoutine);
            }
            flashRoutine = StartCoroutine(Flash());
        }

        // MaterialPropertyBlock змінює колір лише цього об'єкта,
        // не чіпаючи спільний матеріал (інші аптечки не перефарбуються).
        private IEnumerator Flash()
        {
            propertyBlock.SetColor(BaseColorId, flashColor);
            ApplyBlock();

            yield return new WaitForSeconds(flashDuration);

            propertyBlock.Clear(); // повертаємо колір з матеріалу
            ApplyBlock();
            flashRoutine = null;
        }

        private void ApplyBlock()
        {
            foreach (Renderer r in renderers)
            {
                r.SetPropertyBlock(propertyBlock);
            }
        }
    }
}
