using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace VacuumSurvivor
{
    /// Shown on win or loss: the outcome banner, emblem, run stats, record badge, and replay buttons.
    public class EndScreen : MonoBehaviour
    {
        [SerializeField] GameObject root;
        [SerializeField] Text message;
        [SerializeField] Text subtitle;
        [SerializeField] Image emblemImage;
        [SerializeField] Sprite winEmblem;
        [SerializeField] Sprite loseEmblem;
        [SerializeField] Image headerAccent;
        [SerializeField] GameObject newRecordBadge;
        [SerializeField] Text statTime;
        [SerializeField] Text statKills;
        [SerializeField] Text statDust;
        [SerializeField] Text statLevel;
        [SerializeField] Text statScore;

        void Awake() => root.SetActive(false);

        void OnEnable()
        {
            GameEvents.Won += OnWon;
            GameEvents.Lost += OnLost;
        }

        void OnDisable()
        {
            GameEvents.Won -= OnWon;
            GameEvents.Lost -= OnLost;
        }

        void OnWon() => Show("NHÀ SẠCH BONG!", "6 giờ sáng. Chủ vừa thức dậy. May mà mình dọn xong kịp.", UITheme.Teal, true);
        void OnLost() => Show("HẾT PIN RỒI!", "Sáng ra, chủ thấy mình nằm giữa đống rác.", UITheme.Warning, false);

        void Show(string title, string sub, Color color, bool won)
        {
            if (message != null)
            {
                message.text = title;
                message.color = color;
            }
            if (subtitle != null) subtitle.text = sub;
            if (headerAccent != null) headerAccent.color = color;
            if (emblemImage != null)
            {
                Sprite chosen = won ? winEmblem : loseEmblem;
                emblemImage.sprite = chosen;
                emblemImage.enabled = chosen != null;
            }

            root.SetActive(true);
            if (won && root.TryGetComponent<Image>(out var shade))
                StartCoroutine(Sunrise(shade));
            PopulateStats(won);
            PanelEntrance.Play(root, 0.28f);
            root.GetComponentInChildren<Button>()?.Select();
        }

        static System.Collections.IEnumerator Sunrise(Image shade)
        {
            Color night = shade.color;
            Color dawn = new Color(1f, 0.78f, 0.53f, 0.54f);
            for (float t = 0; t < 1f; t += Time.unscaledDeltaTime / 1.2f)
            {
                shade.color = Color.Lerp(night, dawn, t);
                yield return null;
            }
            shade.color = dawn;
        }

        void PopulateStats(bool won)
        {
            var t = RunTracker.Instance;
            if (t == null)
            {
                if (newRecordBadge != null) newRecordBadge.SetActive(false);
                return;
            }

            var s = t.Last;
            int score = s.Score(won);
            int sec = Mathf.Max(0, s.seconds);
            if (statTime != null) statTime.text = $"{sec / 60:00}:{sec % 60:00}";
            if (statKills != null) statKills.text = s.kills.ToString();
            if (statDust != null) statDust.text = $"{s.dust * 12} g";
            if (statLevel != null) statLevel.text = $"Cấp {t.Level}";
            if (statScore != null) statScore.text = score.ToString("N0");

            if (newRecordBadge != null)
            {
                var top = SaveSystem.Load();
                // RunTracker saves before raising Won/Lost, so a strict new record sits at top[0]
                // and beats any previous second-place entry.
                bool demo = GameManager.Instance != null && GameManager.Instance.UsedDemoShortcuts;
                bool isRecord = !demo && score > 0 && top.Count > 0 && score >= top[0].score && (top.Count == 1 || score > top[1].score);
                newRecordBadge.SetActive(isRecord);
            }
        }

        public void PlayAgain() => GameManager.Restart();

        public void ReturnToMenu()
        {
            Time.timeScale = 1f;
            SceneManager.LoadScene("MainMenu");
        }
    }
}
