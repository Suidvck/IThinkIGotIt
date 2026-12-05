using ITGI.Core;
using UnityEngine;

namespace ITGI.Gameplay.Cat
{
    /// <summary>
    /// The physical cat in the workshop (Cat_Care_Route_Events_And_CoverUp_v1 §A5):
    /// scale grows with fatness, sits on its cushion next to the computer desk, and opens the cat panel
    /// when the player presses [E] on it.
    /// </summary>
    public class CatCompanion : MonoBehaviour, IWorkshopInteractable
    {
        [SerializeField] private CatCareManager catCareManager;
        [SerializeField] private WorkshopController workshopController;
        [SerializeField] private Transform catVisual;
        [SerializeField] private Transform cushion;
        [SerializeField] private AudioSource catAudioSource;

        private Vector3 baseScale = Vector3.one;
        private Vector3 baseCushionPosition;

        public Transform Transform => transform;
        public CatCareManager Care => catCareManager;

        public void ConfigureReferences(
            CatCareManager care,
            WorkshopController controller,
            Transform visual,
            Transform cushionTransform,
            AudioSource audioSource)
        {
            catCareManager = care;
            workshopController = controller;
            catVisual = visual;
            cushion = cushionTransform;
            catAudioSource = audioSource;
        }

        private void Awake()
        {
            if (catCareManager == null) catCareManager = FindFirstObjectByType<CatCareManager>();
            if (workshopController == null) workshopController = FindFirstObjectByType<WorkshopController>();
            if (catVisual != null) baseScale = catVisual.localScale;
            if (cushion != null) baseCushionPosition = cushion.position;
        }

        private void OnEnable()
        {
            EventBus.Subscribe<CatStateChangedEvent>(OnCatStateChanged);
        }

        private void OnDisable()
        {
            EventBus.Unsubscribe<CatStateChangedEvent>(OnCatStateChanged);
        }

        private void Start()
        {
            ApplyScale();
        }

        private void OnCatStateChanged(CatStateChangedEvent evt)
        {
            ApplyScale();
        }

        /// <summary>Fatter cat = visibly bigger model (1.00 .. ~1.34).</summary>
        private void ApplyScale()
        {
            if (catVisual == null || catCareManager == null)
            {
                return;
            }

            float scale = catCareManager.VisualScale;
            catVisual.localScale = new Vector3(baseScale.x * scale, baseScale.y * scale, baseScale.z * scale);
        }

        // ------------------------------------------------------------------ IWorkshopInteractable

        public bool CanInteract(WorkshopController controller) => catCareManager != null;

        public string GetInteractPrompt(WorkshopController controller)
        {
            if (catCareManager == null)
            {
                return "แมว";
            }

            string sick = catCareManager.IsSick ? " (ป่วย)" : string.Empty;
            return $"[E] ดูแล{catCareManager.CatName}{sick} — สุขภาพ {catCareManager.Health} · อ้วน {catCareManager.Fatness} · อารมณ์ {catCareManager.Mood}";
        }

        public bool IsWarningPrompt(WorkshopController controller) =>
            catCareManager != null && (catCareManager.IsSick || catCareManager.Health < 30);

        public void Interact(WorkshopController controller)
        {
            if (catCareManager == null)
            {
                return;
            }

            EventBus.Publish(new CatPanelRequestedEvent(catCareManager.CatName));
        }

        /// <summary>Play with the cat (also exposed on the cat panel).</summary>
        public void PlayWithCat()
        {
            catCareManager?.Play();
        }
    }
}
