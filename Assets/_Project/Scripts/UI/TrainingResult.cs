using System;

namespace CPRTrainer
{
    /// <summary>
    /// Підсумок проходження візарда. У ЛР5 цей об'єкт відправлятиметься POST-запитом на сервер.
    /// </summary>
    [Serializable]
    public class TrainingResult
    {
        public string traineeId;
        public string startedAtUtc;     // ISO 8601
        public float durationSeconds;
        public int questionsTotal;
        public int correctAnswers;
        public int errors;
        public int actionsCompleted;
        public int scorePercent;
        public int passScore;
        public bool passed;
    }
}
