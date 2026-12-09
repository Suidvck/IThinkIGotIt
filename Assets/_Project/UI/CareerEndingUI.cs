using System.Text;
using ITGI.Core;
using ITGI.Gameplay;
using ITGI.Gameplay.Progression;
using UnityEngine;
using UnityEngine.UI;

namespace ITGI.UI
{
    /// <summary>
    /// Day-30 career ending card (Career_Progression_And_Ending_v1 §5): 720x520, grade letter, the one-line
    /// ending joke, the six stat rows, the total score, the lie tally and the two closing buttons.
    /// </summary>
    public class CareerEndingUI : MonoBehaviour
    {
        [Header("Wiring")]
        [SerializeField] private CareerProgressManager careerManager;
        [SerializeField] private WorkshopController workshopController;

        [Header("Card")]
        [SerializeField] private GameObject backdropRoot;
        [SerializeField] private Text gradeText;
        [SerializeField] private Text endingLineText;
        [SerializeField] private Text rowsText;
        [SerializeField] private Text scoreText;
        [SerializeField] private Text liesText;
        [SerializeField] private Text rewardText;
        [SerializeField] private Button restartButton;
        [SerializeField] private Button endlessButton;
        [SerializeField] private ScrollRect contentScrollRect;

        private bool isOpen;

        public bool IsOpen => isOpen;
        public ScrollRect ContentScrollRect => contentScrollRect;

        private void Awake()
        {
            if (careerManager == null) careerManager = FindFirstObjectByType<CareerProgressManager>();
            if (workshopController == null) workshopController = FindFirstObjectByType<WorkshopController>();
        }

        private void OnEnable()
        {
            EventBus.Subscribe<CareerEndedEvent>(OnCareerEnded);

            if (restartButton != null) { restartButton.onClick.RemoveAllListeners(); restartButton.onClick.AddListener(HandleRestart); }
            if (endlessButton != null) { endlessButton.onClick.RemoveAllListeners(); endlessButton.onClick.AddListener(HandleEndless); }
        }

        private void OnDisable()
        {
            EventBus.Unsubscribe<CareerEndedEvent>(OnCareerEnded);
        }

        private void Start()
        {
            if (backdropRoot != null) backdropRoot.SetActive(false);
            isOpen = false;
        }

        public void ConfigureReferences(
            CareerProgressManager manager,
            WorkshopController controller,
            GameObject root,
            Text grade,
            Text endingLine,
            Text rows,
            Text score,
            Text lies,
            Text reward,
            Button restart,
            Button endless)
        {
            careerManager = manager;
            workshopController = controller;
            backdropRoot = root;
            gradeText = grade;
            endingLineText = endingLine;
            rowsText = rows;
            scoreText = score;
            liesText = lies;
            rewardText = reward;
            restartButton = restart;
            endlessButton = endless;
        }

        public void ConfigureScrollView(ScrollRect scroll)
        {
            contentScrollRect = scroll;
        }

        private void OnCareerEnded(CareerEndedEvent evt)
        {
            if (backdropRoot != null) backdropRoot.SetActive(true);
            isOpen = true;
            workshopController?.SetModalOpenState(true);

            if (gradeText != null)
            {
                gradeText.text = $"อันดับ {evt.GradeLetter}";
                gradeText.color = evt.GradeIndex >= (int)CareerGrade.A ? CleanUITheme.SuccessEmerald
                    : (evt.GradeIndex == (int)CareerGrade.B ? CleanUITheme.TextAmber : CleanUITheme.TextDanger);
            }

            if (endingLineText != null)
            {
                endingLineText.text = evt.EndingLine;
                endingLineText.color = CleanUITheme.TextPrimary;
            }

            CareerSnapshot snap = careerManager != null ? careerManager.Snapshot : default;
            if (rowsText != null)
            {
                StringBuilder sb = new StringBuilder();
                sb.Append($"เงินคงเหลือ: ฿{snap.Money}\n");
                sb.Append($"ชื่อเสียง: {snap.Reputation}\n");
                sb.Append($"สัญญาที่ส่งสำเร็จ: {snap.Deliveries}/12\n");
                sb.Append($"Heat: {snap.Heat}\n");
                sb.Append($"ค่าปรับที่จ่ายไป: ฿{snap.TotalFinesPaid}\n");
                sb.Append($"อันดับแมว: {snap.CatRank}");
                rowsText.text = sb.ToString();
                rowsText.color = CleanUITheme.TextSecondary;
            }

            if (scoreText != null)
            {
                int next = CareerGradeRules.NextThreshold(snap.Score);
                scoreText.text = next > 0
                    ? $"คะแนนรวม: {evt.Score}  (อีก {next - evt.Score} คะแนนถึงเกณฑ์ถัดไป)"
                    : $"คะแนนรวม: {evt.Score}  (ถึงเกณฑ์สูงสุดแล้ว)";
                scoreText.color = CleanUITheme.TextAmber;
            }

            if (liesText != null)
            {
                int survived = Mathf.Max(0, snap.LiesTold - snap.LiesCaught);
                liesText.text = $"โกหกลูกค้าทั้งหมด {snap.LiesTold} ครั้ง — รอด {survived} ครั้ง";
                liesText.color = CleanUITheme.TextSecondary;
            }

            if (rewardText != null)
            {
                rewardText.text = evt.Reward > 0 ? $"โบนัสปิดรอบ: +฿{evt.Reward}" : "รอบนี้ไม่มีโบนัสปิดรอบ";
                rewardText.color = evt.Reward > 0 ? CleanUITheme.TextAmber : CleanUITheme.TextMuted;
            }

            Canvas.ForceUpdateCanvases();
            if (contentScrollRect != null) contentScrollRect.verticalNormalizedPosition = 1f;
        }

        private void HandleRestart()
        {
            careerManager?.ResetForNewRun();
            Close();
        }

        private void HandleEndless()
        {
            careerManager?.SetEndlessMode(true);
            Close();
        }

        private void Close()
        {
            isOpen = false;
            if (backdropRoot != null) backdropRoot.SetActive(false);
            workshopController?.SetModalOpenState(false);
        }
    }
}
