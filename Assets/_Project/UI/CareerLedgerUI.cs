using System.Text;
using ITGI.Core;
using ITGI.Gameplay.Progression;
using UnityEngine;
using UnityEngine.UI;

namespace ITGI.UI
{
    /// <summary>
    /// 5th computer tab "สมุดบัญชีอู่" (Career_Progression_And_Ending_v1 §6): day x/30, the six ledger goals
    /// with ticks, the live score / projected grade and the career counters. Read-only — no button changes
    /// any value.
    /// </summary>
    public class CareerLedgerUI : MonoBehaviour
    {
        [SerializeField] private CareerProgressManager careerManager;
        [SerializeField] private GameObject panelRoot;
        [SerializeField] private Text dayText;
        [SerializeField] private Text scoreText;
        [SerializeField] private Text gradeText;
        [SerializeField] private Text goalsText;
        [SerializeField] private Text countersText;

        private bool subscribed;

        public bool IsOpen => panelRoot != null && panelRoot.activeSelf;

        private void Awake()
        {
            if (careerManager == null) careerManager = FindFirstObjectByType<CareerProgressManager>();
        }

        private void OnEnable()
        {
            if (!subscribed)
            {
                EventBus.Subscribe<CareerProgressChangedEvent>(OnCareerChanged);
                subscribed = true;
            }
        }

        private void OnDisable()
        {
            if (subscribed)
            {
                EventBus.Unsubscribe<CareerProgressChangedEvent>(OnCareerChanged);
                subscribed = false;
            }
        }

        public void ConfigureReferences(
            CareerProgressManager manager,
            GameObject root,
            Text dayLabel,
            Text scoreLabel,
            Text gradeLabel,
            Text goalsLabel,
            Text countersLabel)
        {
            careerManager = manager;
            panelRoot = root;
            dayText = dayLabel;
            scoreText = scoreLabel;
            gradeText = gradeLabel;
            goalsText = goalsLabel;
            countersText = countersLabel;
        }

        private void OnCareerChanged(CareerProgressChangedEvent evt)
        {
            if (IsOpen) Refresh();
        }

        /// <summary>Called by the terminal whenever the ledger tab becomes visible.</summary>
        public void Refresh()
        {
            if (careerManager == null)
            {
                careerManager = FindFirstObjectByType<CareerProgressManager>();
            }
            if (careerManager == null)
            {
                return;
            }

            CareerSnapshot snap = careerManager.Snapshot;

            if (dayText != null)
            {
                dayText.text = $"วันที่ {snap.Day}/{CareerGradeRules.CareerLengthDays} ของรอบอาชีพ";
                dayText.color = CleanUITheme.TextAmber;
            }

            if (scoreText != null)
            {
                int next = CareerGradeRules.NextThreshold(snap.Score);
                string nextPart = next > 0 ? $"  •  อีก {next - snap.Score} คะแนนถึงเกณฑ์ถัดไป" : "  •  ถึงเกณฑ์สูงสุดแล้ว";
                scoreText.text = $"คะแนนประมาณการตอนนี้: {snap.Score}{nextPart}";
                scoreText.color = CleanUITheme.TextPrimary;
            }

            if (gradeText != null)
            {
                gradeText.text = $"ถ้าจบตอนนี้จะได้อันดับ {CareerGradeRules.GetGradeLetter(snap.Grade)}  (S ≥260 · A 170-259 · B 90-169 · C <90)";
                gradeText.color = snap.Grade == CareerGrade.S ? CleanUITheme.SuccessEmerald
                    : (snap.Grade == CareerGrade.C ? CleanUITheme.TextDanger : CleanUITheme.TextAmber);
            }

            if (goalsText != null)
            {
                (string label, bool done)[] goals = careerManager.GetLedgerGoals();
                StringBuilder sb = new StringBuilder();
                for (int i = 0; i < goals.Length; i++)
                {
                    sb.Append(goals[i].done ? "☑ " : "☐ ");
                    sb.Append(goals[i].label);
                    if (i < goals.Length - 1) sb.Append('\n');
                }
                goalsText.text = sb.ToString();
                goalsText.color = CleanUITheme.TextPrimary;
            }

            if (countersText != null)
            {
                int survived = Mathf.Max(0, snap.LiesTold - snap.LiesCaught);
                countersText.text =
                    $"สัญญาที่ส่งสำเร็จ: {snap.Deliveries}  •  รายได้ค่าจ้างรวม: ฿{snap.TotalContractIncome}\n" +
                    $"ค่าปรับที่จ่ายไป: ฿{snap.TotalFinesPaid}  •  งานพิเศษที่ทำสำเร็จ: {snap.SpecialOffersDone}\n" +
                    $"โกหกลูกค้า {snap.LiesTold} ครั้ง — รอด {survived} ครั้ง  •  อันดับแมว: {snap.CatRank}\n" +
                    $"Heat: {snap.Heat}  •  ชื่อเสียง: {snap.Reputation}  •  เงินคงเหลือ: ฿{snap.Money}";
                countersText.color = CleanUITheme.TextSecondary;
            }
        }
    }
}
