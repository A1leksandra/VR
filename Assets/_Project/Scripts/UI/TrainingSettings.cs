using System;
using UnityEngine;

namespace CPRTrainer
{
    /// <summary>
    /// Дані форми «Налаштування тренування»: ID слухача, перемикачі та слайдери.
    /// Зберігаються між запусками в PlayerPrefs у вигляді JSON.
    /// </summary>
    [Serializable]
    public class TrainingSettings
    {
        private const string PrefsKey = "CPRTrainer.TrainingSettings";

        public string traineeId = "";
        public bool showHints = true;
        public bool shuffleAnswers = true;
        public float tabletDistance = 0.5f;   // м
        public int passScore = 80;            // %

        public static TrainingSettings Load()
        {
            string json = PlayerPrefs.GetString(PrefsKey, "");
            if (string.IsNullOrEmpty(json))
            {
                return new TrainingSettings();
            }

            try
            {
                return JsonUtility.FromJson<TrainingSettings>(json);
            }
            catch (ArgumentException)
            {
                Debug.LogWarning("[Settings] Збережені налаштування пошкоджені — беру значення за замовчуванням.");
                return new TrainingSettings();
            }
        }

        public void Save()
        {
            PlayerPrefs.SetString(PrefsKey, JsonUtility.ToJson(this));
            PlayerPrefs.Save();
        }

        public TrainingSettings Clone()
        {
            return (TrainingSettings)MemberwiseClone();
        }
    }
}
