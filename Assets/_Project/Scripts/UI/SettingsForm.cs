using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CPRTrainer
{
    /// <summary>
    /// Екран «Форма» на планшеті: ID слухача, два перемикачі, два слайдери,
    /// кнопки «Зберегти», «Скинути» і «Почати тест».
    /// Слухачі кнопок і полів підключаються з коду — в Inspector треба лише вказати посилання.
    /// </summary>
    public class SettingsForm : MonoBehaviour
    {
        [Header("Поля форми")]
        [SerializeField] private TMP_InputField traineeIdInput;
        [SerializeField] private Toggle hintsToggle;
        [SerializeField] private Toggle shuffleToggle;
        [SerializeField] private Slider distanceSlider;     // 35–70 см
        [SerializeField] private TMP_Text distanceValue;
        [SerializeField] private Slider passScoreSlider;    // 50–100 %
        [SerializeField] private TMP_Text passScoreValue;

        [Header("Кнопки")]
        [SerializeField] private Button saveButton;
        [SerializeField] private Button resetButton;
        [SerializeField] private Button startButton;

        [Tooltip("Рядок для повідомлень: «Збережено», «Введіть ID» тощо")]
        [SerializeField] private TMP_Text statusText;

        [Header("Зв'язки")]
        [SerializeField] private TabletMenu tablet;
        [SerializeField] private TrainingWizard wizard;

        private TrainingSettings settings;

        public TrainingSettings Current => ReadFromUi();

        private void Awake()
        {
            distanceSlider.minValue = 35f;
            distanceSlider.maxValue = 70f;
            distanceSlider.wholeNumbers = true;
            passScoreSlider.minValue = 50f;
            passScoreSlider.maxValue = 100f;
            passScoreSlider.wholeNumbers = true;

            distanceSlider.onValueChanged.AddListener(OnDistanceChanged);
            passScoreSlider.onValueChanged.AddListener(OnPassScoreChanged);
            saveButton.onClick.AddListener(Save);
            resetButton.onClick.AddListener(ResetToDefaults);
            startButton.onClick.AddListener(StartTest);

            settings = TrainingSettings.Load();
            WriteToUi(settings);
            SetStatus(string.IsNullOrEmpty(settings.traineeId)
                ? "Введіть ID слухача і натисніть «Почати тест»"
                : "Налаштування завантажено");
        }

        private void OnDistanceChanged(float centimeters)
        {
            distanceValue.text = $"{centimeters:F0} см";
            if (tablet != null)
            {
                tablet.Distance = centimeters / 100f;
            }
        }

        private void OnPassScoreChanged(float percent)
        {
            passScoreValue.text = $"{percent:F0} %";
        }

        public void Save()
        {
            settings = ReadFromUi();
            settings.Save();
            SetStatus("Збережено");
            Debug.Log($"[Form] Налаштування збережено: {JsonUtility.ToJson(settings)}");
        }

        public void ResetToDefaults()
        {
            settings = new TrainingSettings();
            WriteToUi(settings);
            SetStatus("Значення скинуто (натисніть «Зберегти», щоб записати)");
            Debug.Log("[Form] Форму скинуто до значень за замовчуванням");
        }

        private void StartTest()
        {
            TrainingSettings current = ReadFromUi();
            if (string.IsNullOrWhiteSpace(current.traineeId))
            {
                SetStatus("<color=#FF5555>Спершу введіть ID слухача</color>");
                return;
            }

            if (wizard == null)
            {
                SetStatus("Візард ще не підключено (поле Wizard у SettingsForm)");
                return;
            }

            SetStatus("");
            wizard.Begin(current);
        }

        private TrainingSettings ReadFromUi()
        {
            return new TrainingSettings
            {
                traineeId = traineeIdInput.text.Trim(),
                showHints = hintsToggle.isOn,
                shuffleAnswers = shuffleToggle.isOn,
                tabletDistance = distanceSlider.value / 100f,
                passScore = Mathf.RoundToInt(passScoreSlider.value),
            };
        }

        private void WriteToUi(TrainingSettings s)
        {
            traineeIdInput.text = s.traineeId;
            hintsToggle.isOn = s.showHints;
            shuffleToggle.isOn = s.shuffleAnswers;
            // SetValueWithoutNotify не викликає onValueChanged, тому підписи оновлюємо вручну.
            distanceSlider.SetValueWithoutNotify(s.tabletDistance * 100f);
            passScoreSlider.SetValueWithoutNotify(s.passScore);
            OnDistanceChanged(distanceSlider.value);
            OnPassScoreChanged(passScoreSlider.value);
        }

        private void SetStatus(string message)
        {
            if (statusText != null)
            {
                statusText.text = message;
            }
        }
    }
}
