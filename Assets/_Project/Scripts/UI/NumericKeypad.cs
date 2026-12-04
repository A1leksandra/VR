using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CPRTrainer
{
    /// <summary>
    /// Віртуальна цифрова клавіатура для поля «ID слухача».
    /// У VR немає фізичної клавіатури, тому кнопки 0–9, «&lt;» (стерти символ) і «C» (очистити)
    /// створюються з коду з однієї кнопки-шаблону. Батьківський об'єкт має мати Grid Layout Group.
    /// </summary>
    public class NumericKeypad : MonoBehaviour
    {
        [Tooltip("Поле, в яке вводяться цифри")]
        [SerializeField] private TMP_InputField target;

        [Tooltip("Кнопка-шаблон (дочірня, вимкнена). З неї створюються всі клавіші")]
        [SerializeField] private Button keyTemplate;

        [SerializeField] private int maxLength = 6;

        private static readonly string[] Keys = { "1", "2", "3", "4", "5", "6", "7", "8", "9", "C", "0", "<" };

        private void Awake()
        {
            if (target == null || keyTemplate == null)
            {
                Debug.LogWarning("[Keypad] Не вказано Target або Key Template.");
                return;
            }

            keyTemplate.gameObject.SetActive(false);
            foreach (string key in Keys)
            {
                CreateKey(key);
            }
        }

        private void CreateKey(string key)
        {
            Button button = Instantiate(keyTemplate, keyTemplate.transform.parent);
            button.name = $"Key_{key}";
            button.gameObject.SetActive(true);

            TMP_Text label = button.GetComponentInChildren<TMP_Text>();
            if (label != null)
            {
                label.text = key;
            }

            button.onClick.AddListener(() => Press(key));
        }

        private void Press(string key)
        {
            string text = target.text ?? "";
            switch (key)
            {
                case "C":
                    text = "";
                    break;
                case "<":
                    if (text.Length > 0)
                    {
                        text = text.Substring(0, text.Length - 1);
                    }
                    break;
                default:
                    if (text.Length < maxLength)
                    {
                        text += key;
                    }
                    break;
            }

            target.text = text;
        }
    }
}
