using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace CPRTrainer
{
    /// <summary>
    /// Покроковий візард «Алгоритм СЛР» — скінченний автомат (State Machine).
    /// Кроки бувають двох типів:
    ///   Question — питання з трьома варіантами, відповідь перевіряється;
    ///   PlaceAed / HandsOnChest — практична дія в сцені, крок завершується подією
    ///   від PlacementZoneFeedback (ЛР2) або HandPlacementZone (ЛР1).
    /// Стани: Form → Question/Action → Feedback → … → Result.
    /// Скрипт має бути на об'єкті, який не вимикається (корінь планшета),
    /// інакше дії, виконані при закритому планшеті, не зарахуються.
    /// </summary>
    public class TrainingWizard : MonoBehaviour
    {
        public enum StepType { Question, PlaceAed, HandsOnChest }

        public enum State { Form, Question, Action, Feedback, Result }

        [Serializable]
        public class Step
        {
            public StepType type = StepType.Question;
            public string title;
            [TextArea(2, 4)] public string text;
            public string[] answers = new string[3];
            [Range(0, 2)] public int correctIndex;
            [TextArea(2, 4)] public string hint;
        }

        [Header("Екрани планшета")]
        [SerializeField] private GameObject formPanel;
        [SerializeField] private GameObject wizardPanel;
        [SerializeField] private GameObject resultPanel;

        [Header("Екран кроку")]
        [SerializeField] private TMP_Text progressText;
        [SerializeField] private TMP_Text titleText;
        [SerializeField] private TMP_Text bodyText;
        [SerializeField] private Button[] answerButtons = new Button[3];
        [SerializeField] private TMP_Text feedbackText;
        [SerializeField] private Button nextButton;

        [Header("Екран результату")]
        [SerializeField] private TMP_Text resultText;
        [SerializeField] private Button restartButton;
        [SerializeField] private Button toFormButton;

        [Header("Практичні дії в сцені")]
        [SerializeField] private PlacementZoneFeedback aedZone;
        [SerializeField] private HandPlacementZone chestZone;
        [SerializeField] private TabletMenu tablet;

        [Header("Кроки (заповнюються автоматично при додаванні компонента)")]
        [SerializeField] private List<Step> steps = new List<Step>();

        [SerializeField] private Color correctColor = new Color(0.3f, 0.85f, 0.4f);
        [SerializeField] private Color wrongColor = new Color(0.95f, 0.35f, 0.35f);

        public UnityEvent onFinished;
        public event Action<TrainingResult> Finished;

        public State CurrentState { get; private set; } = State.Form;
        public TrainingResult LastResult { get; private set; }

        private TrainingSettings settings;
        private int stepIndex;
        private int[] answerOrder = { 0, 1, 2 };   // який варіант показано на кнопці i
        private int errors;
        private int correctAnswers;
        private int actionsCompleted;
        private float startTime;
        private DateTime startedAtUtc;

        private void Reset()
        {
            steps = CreateDefaultSteps();
        }

        private void Awake()
        {
            if (steps == null || steps.Count == 0)
            {
                steps = CreateDefaultSteps();
            }

            for (int i = 0; i < answerButtons.Length; i++)
            {
                int buttonIndex = i; // окрема змінна для замикання
                answerButtons[i].onClick.AddListener(() => OnAnswer(buttonIndex));
            }
            nextButton.onClick.AddListener(Next);
            restartButton.onClick.AddListener(() => Begin(settings));
            toFormButton.onClick.AddListener(ShowForm);

            ShowForm();
        }

        private void OnEnable()
        {
            if (aedZone != null) aedZone.onPlaced.AddListener(OnAedPlaced);
            if (chestZone != null) chestZone.onHoldConfirmed.AddListener(OnHandsConfirmed);
        }

        private void OnDisable()
        {
            if (aedZone != null) aedZone.onPlaced.RemoveListener(OnAedPlaced);
            if (chestZone != null) chestZone.onHoldConfirmed.RemoveListener(OnHandsConfirmed);
        }

        // ---------- Переходи між станами ----------

        public void ShowForm()
        {
            SetState(State.Form);
        }

        public void Begin(TrainingSettings trainingSettings)
        {
            settings = trainingSettings ?? new TrainingSettings();
            stepIndex = 0;
            errors = 0;
            correctAnswers = 0;
            actionsCompleted = 0;
            startTime = Time.time;
            startedAtUtc = DateTime.UtcNow;

            Debug.Log($"[Wizard] Старт тесту, слухач {settings.traineeId}");
            ShowStep();
        }

        private void ShowStep()
        {
            Step step = steps[stepIndex];
            progressText.text = $"Крок {stepIndex + 1} з {steps.Count}";
            titleText.text = step.title;
            bodyText.text = step.text;
            feedbackText.text = "";
            nextButton.gameObject.SetActive(false);

            if (step.type == StepType.Question)
            {
                answerOrder = settings.shuffleAnswers ? Shuffled(3) : new[] { 0, 1, 2 };
                for (int i = 0; i < answerButtons.Length; i++)
                {
                    answerButtons[i].gameObject.SetActive(true);
                    answerButtons[i].interactable = true;
                    SetButtonColor(answerButtons[i], Color.white);
                    SetButtonLabel(answerButtons[i], step.answers[answerOrder[i]]);
                }
                SetState(State.Question);
                return;
            }

            // Практична дія: варіантів відповіді немає, чекаємо на подію зі сцени.
            foreach (Button button in answerButtons)
            {
                button.gameObject.SetActive(false);
            }
            feedbackText.text = "Виконайте дію в сцені — крок зарахується автоматично";
            SetState(State.Action);

            // AED могли поставити ще до цього кроку — тоді зараховуємо одразу.
            if (step.type == StepType.PlaceAed && aedZone != null && aedZone.IsOccupied)
            {
                CompleteAction("AED уже стоїть поруч із пацієнтом");
            }
        }

        private void OnAnswer(int buttonIndex)
        {
            if (CurrentState != State.Question)
            {
                return;
            }

            Step step = steps[stepIndex];
            int chosen = answerOrder[buttonIndex];
            bool correct = chosen == step.correctIndex;

            for (int i = 0; i < answerButtons.Length; i++)
            {
                answerButtons[i].interactable = false;
                if (answerOrder[i] == step.correctIndex)
                {
                    SetButtonColor(answerButtons[i], correctColor);
                }
            }

            if (correct)
            {
                correctAnswers++;
                feedbackText.text = "<color=#4CD964>Правильно!</color>";
            }
            else
            {
                errors++;
                SetButtonColor(answerButtons[buttonIndex], wrongColor);
                feedbackText.text = "<color=#FF5555>Неправильно.</color>";
            }

            if (settings.showHints && !string.IsNullOrEmpty(step.hint))
            {
                feedbackText.text += " " + step.hint;
            }

            Debug.Log($"[Wizard] Крок {stepIndex + 1}: {(correct ? "правильно" : "помилка")}");
            EnterFeedback();
        }

        private void OnAedPlaced()
        {
            if (CurrentState == State.Action && steps[stepIndex].type == StepType.PlaceAed)
            {
                CompleteAction("AED встановлено поруч із пацієнтом");
            }
        }

        private void OnHandsConfirmed()
        {
            if (CurrentState == State.Action && steps[stepIndex].type == StepType.HandsOnChest)
            {
                CompleteAction("Руки в правильному положенні");
            }
        }

        private void CompleteAction(string message)
        {
            actionsCompleted++;
            feedbackText.text = $"<color=#4CD964>Виконано: {message}</color>";
            Debug.Log($"[Wizard] Крок {stepIndex + 1}: дію виконано");

            // Дію часто виконують із закритим планшетом — відкриваємо його, щоб показати результат.
            if (tablet != null && !tablet.IsOpen)
            {
                tablet.Open();
            }
            EnterFeedback();
        }

        private void EnterFeedback()
        {
            nextButton.gameObject.SetActive(true);
            SetButtonLabel(nextButton, stepIndex == steps.Count - 1 ? "Завершити" : "Далі");
            SetState(State.Feedback);
        }

        private void Next()
        {
            if (CurrentState != State.Feedback)
            {
                return;
            }

            stepIndex++;
            if (stepIndex < steps.Count)
            {
                ShowStep();
            }
            else
            {
                Finish();
            }
        }

        private void Finish()
        {
            int questions = steps.FindAll(s => s.type == StepType.Question).Count;
            int actions = steps.Count - questions;
            int score = questions == 0 ? 100 : Mathf.RoundToInt(100f * correctAnswers / questions);

            LastResult = new TrainingResult
            {
                traineeId = settings.traineeId,
                startedAtUtc = startedAtUtc.ToString("o"),
                durationSeconds = Mathf.Round((Time.time - startTime) * 10f) / 10f,
                questionsTotal = questions,
                correctAnswers = correctAnswers,
                errors = errors,
                actionsCompleted = actionsCompleted,
                scorePercent = score,
                passScore = settings.passScore,
                passed = score >= settings.passScore && actionsCompleted == actions,
            };

            TimeSpan time = TimeSpan.FromSeconds(LastResult.durationSeconds);
            string verdict = LastResult.passed
                ? "<color=#4CD964>ЗАРАХОВАНО</color>"
                : "<color=#FF5555>НЕ ЗАРАХОВАНО</color>";
            resultText.text =
                $"Слухач: {LastResult.traineeId}\n" +
                $"Час: {time.Minutes:D2}:{time.Seconds:D2}\n" +
                $"Правильних відповідей: {correctAnswers} з {questions}\n" +
                $"Помилок: {errors}\n" +
                $"Практичних дій: {actionsCompleted} з {actions}\n" +
                $"Результат: {score} % (прохідний {settings.passScore} %)\n\n" +
                verdict;

            Debug.Log($"[Wizard] Результат: {JsonUtility.ToJson(LastResult)}");
            SetState(State.Result);
            onFinished?.Invoke();
            Finished?.Invoke(LastResult);
        }

        // ---------- Допоміжне ----------

        private void SetState(State state)
        {
            CurrentState = state;
            formPanel.SetActive(state == State.Form);
            wizardPanel.SetActive(state == State.Question || state == State.Action || state == State.Feedback);
            resultPanel.SetActive(state == State.Result);
        }

        private static void SetButtonLabel(Button button, string text)
        {
            TMP_Text label = button.GetComponentInChildren<TMP_Text>(true);
            if (label != null)
            {
                label.text = text;
            }
        }

        private static void SetButtonColor(Button button, Color color)
        {
            if (button.targetGraphic != null)
            {
                button.targetGraphic.color = color;
            }
        }

        private static int[] Shuffled(int count)
        {
            int[] order = new int[count];
            for (int i = 0; i < count; i++) order[i] = i;
            for (int i = count - 1; i > 0; i--) // тасування Фішера–Єйтса
            {
                int j = UnityEngine.Random.Range(0, i + 1);
                (order[i], order[j]) = (order[j], order[i]);
            }
            return order;
        }

        private static List<Step> CreateDefaultSteps()
        {
            return new List<Step>
            {
                QuestionStep("Безпека",
                    "Ви бачите людину, що лежить нерухомо. Що робите насамперед?",
                    "Переконуюся, що місце безпечне для мене і постраждалого",
                    "Одразу починаю компресії",
                    "Даю постраждалому воду",
                    "Рятувальник не повинен стати ще одним постраждалим."),
                QuestionStep("Свідомість",
                    "Як перевірити, чи постраждалий при свідомості?",
                    "Гучно звернутися і легенько потрусити за плечі",
                    "Перевірити пульс на зап'ясті",
                    "Бризнути водою в обличчя",
                    "Голосно звертаємося і обережно трусимо за плечі."),
                QuestionStep("Дихання і виклик допомоги",
                    "Постраждалий не реагує і не дихає нормально. Що далі?",
                    "Викликати 103 (112) і попросити принести AED",
                    "Чекати, поки він опритомніє",
                    "Покласти в стабільне положення і піти по допомогу",
                    "Рідкі судомні вдихи — не нормальне дихання. Викликаємо допомогу і починаємо СЛР."),
                ActionStep(StepType.PlaceAed, "Принесіть AED",
                    "Візьміть AED зі стенду і поставте в зону поруч із головою пацієнта."),
                QuestionStep("Положення рук",
                    "Куди покласти руки для компресій?",
                    "На центр грудної клітки (нижня половина грудини)",
                    "На ліву частину грудей над серцем",
                    "На верхню частину живота",
                    "Основа долоні — на центрі грудної клітки, друга рука зверху."),
                ActionStep(StepType.HandsOnChest, "Покладіть руки",
                    "Покладіть руки на центр грудної клітки манекена і втримуйте 2 секунди."),
                QuestionStep("Компресії",
                    "Які частота і глибина компресій у дорослого?",
                    "100–120 за хвилину, глибина 5–6 см",
                    "60–80 за хвилину, глибина 2–3 см",
                    "150 за хвилину, глибина 8–10 см",
                    "Тиснемо сильно і часто, даючи грудній клітці повністю розправитися."),
                QuestionStep("Вдихи",
                    "Яке співвідношення компресій і рятувальних вдихів?",
                    "30 : 2",
                    "15 : 1",
                    "5 : 1",
                    "30 компресій, потім 2 вдихи; без маски можна робити лише компресії."),
                QuestionStep("AED",
                    "Коли використовувати AED?",
                    "Щойно його принесли: увімкнути і виконувати голосові вказівки",
                    "Лише після 10 хвилин СЛР",
                    "Лише якщо постраждалий при свідомості",
                    "Чим раніше дефібриляція, тим більше шансів на виживання."),
            };
        }

        private static Step QuestionStep(string title, string text, string correct, string wrong1, string wrong2, string hint)
        {
            return new Step
            {
                type = StepType.Question,
                title = title,
                text = text,
                answers = new[] { correct, wrong1, wrong2 },
                correctIndex = 0,
                hint = hint,
            };
        }

        private static Step ActionStep(StepType type, string title, string text)
        {
            return new Step { type = type, title = title, text = text, answers = new string[3] };
        }
    }
}
