using System.Collections.Generic;
using ITGI.Core;
using ITGI.Data;
using UnityEngine;

namespace ITGI.Gameplay.Contracts
{
    public enum CustomerJobCallState
    {
        Idle = 0,
        Ringing = 1,
        Offering = 2
    }

    /// <summary>
    /// Replaces the static Computer ClientJobs tab with incoming phone calls from clients.
    /// Rings only during Build mode when no contract is active, no modal is open, and no post-delivery
    /// callback complaint is active or queued.
    /// </summary>
    public class CustomerJobCallManager : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private WorkshopController workshopController;
        [SerializeField] private ContractManager contractManager;
        [SerializeField] private CallbackComplaintManager callbackComplaintManager;

        [Header("Audio")]
        [SerializeField] private AudioSource phoneAudioSource;
        [SerializeField] private AudioClip ringClip;
        [SerializeField] private AudioClip hangupClip;

        [Header("Pacing (Seconds)")]
        [SerializeField] private float initialDelaySeconds = 5f;
        [SerializeField] private float afterCompleteOrCancelDelaySeconds = 11f;
        [SerializeField] private float afterDeclineDelaySeconds = 9f;
        [SerializeField] private float afterConsecutiveDeclinesDelaySeconds = 22f;
        [SerializeField] private float ringDurationSeconds = 18f;

        private readonly List<string> recentOfferedIds = new List<string>(2);
        private CustomerJobCallState state = CustomerJobCallState.Idle;
        private ContractSO currentOffer;
        private float pendingDelaySeconds;
        private float nextCallReadyTime = -1f;
        private float ringDeadline = -1f;
        private int consecutiveDeclineCount;
        private string lastOfferedId = string.Empty;
        private bool hadActiveContractLastFrame;

        public CustomerJobCallState State => state;
        public ContractSO CurrentOffer => currentOffer;
        public float RingDurationSeconds => ringDurationSeconds;
        public float RemainingRingSeconds => state == CustomerJobCallState.Ringing ? Mathf.Max(0f, ringDeadline - Time.time) : 0f;
        public int ConsecutiveDeclineCount => consecutiveDeclineCount;
        public bool IsCallActive => state != CustomerJobCallState.Idle;
        public bool IsRinging => state == CustomerJobCallState.Ringing;
        public bool IsOffering => state == CustomerJobCallState.Offering;
        public AudioClip RingClip => ringClip;
        public AudioClip HangupClip => hangupClip;

        public void ConfigureReferences(
            WorkshopController workshop,
            ContractManager contracts,
            CallbackComplaintManager callbacks,
            AudioSource audioSource,
            AudioClip ring,
            AudioClip hangup)
        {
            workshopController = workshop;
            contractManager = contracts;
            callbackComplaintManager = callbacks;
            phoneAudioSource = audioSource;
            ringClip = ring;
            hangupClip = hangup;
        }

        private void Awake()
        {
            if (workshopController == null) workshopController = FindFirstObjectByType<WorkshopController>();
            if (contractManager == null) contractManager = GetComponent<ContractManager>();
            if (contractManager == null) contractManager = FindFirstObjectByType<ContractManager>();
            if (callbackComplaintManager == null) callbackComplaintManager = GetComponent<CallbackComplaintManager>();
            if (callbackComplaintManager == null) callbackComplaintManager = FindFirstObjectByType<CallbackComplaintManager>();
            pendingDelaySeconds = initialDelaySeconds;
        }

        private void OnEnable()
        {
            EventBus.Subscribe<ContractEvaluatedEvent>(OnContractEvaluated);
            EventBus.Subscribe<CallbackCallOpenedEvent>(OnCallbackCallOpened);
        }

        private void OnDisable()
        {
            EventBus.Unsubscribe<ContractEvaluatedEvent>(OnContractEvaluated);
            EventBus.Unsubscribe<CallbackCallOpenedEvent>(OnCallbackCallOpened);
            StopPhoneClip();
        }

        private void Update()
        {
            bool hasActive = contractManager != null && contractManager.HasActiveContract;
            if (hadActiveContractLastFrame && !hasActive)
            {
                pendingDelaySeconds = afterCompleteOrCancelDelaySeconds;
                nextCallReadyTime = -1f;
            }
            hadActiveContractLastFrame = hasActive;

            if (state == CustomerJobCallState.Ringing)
            {
                if (IsBlockedForIncomingCall())
                {
                    InterruptRingingSilently();
                    return;
                }

                if (Time.time >= ringDeadline)
                {
                    HandleRingTimeout();
                }
                return;
            }

            if (state == CustomerJobCallState.Idle)
            {
                if (IsBlockedForIncomingCall())
                {
                    nextCallReadyTime = -1f;
                    return;
                }

                if (nextCallReadyTime < 0f)
                {
                    nextCallReadyTime = Time.time + Mathf.Max(0.1f, pendingDelaySeconds);
                    return;
                }

                if (Time.time >= nextCallReadyTime)
                {
                    TriggerIncomingCallNow();
                }
            }
        }

        public bool IsCallbackBusy()
        {
            return callbackComplaintManager != null &&
                   (callbackComplaintManager.State != CallbackCallState.None || callbackComplaintManager.QueuedCount > 0);
        }

        public bool IsBlockedForIncomingCall()
        {
            if (contractManager == null || contractManager.HasActiveContract)
            {
                return true;
            }

            if (workshopController == null || workshopController.CurrentMode != WorkshopMode.Build || workshopController.IsAnyModalOpen)
            {
                return true;
            }

            if (IsCallbackBusy())
            {
                return true;
            }

            return false;
        }

        public bool TriggerIncomingCallNow(ContractSO forcedContract = null)
        {
            if (state != CustomerJobCallState.Idle || IsBlockedForIncomingCall())
            {
                return false;
            }

            ContractSO selected = SelectNextContract(forcedContract);
            if (selected == null)
            {
                return false;
            }

            RecordOfferedContract(selected.ContractId);
            currentOffer = selected;
            state = CustomerJobCallState.Ringing;
            ringDeadline = Time.time + Mathf.Max(1f, ringDurationSeconds);
            nextCallReadyTime = -1f;

            PlayPhoneClip(ringClip, loop: true);

            EventBus.Publish(new JobCallRingingEvent(
                selected.ContractId,
                selected.Title,
                selected.ClientName,
                (int)selected.Archetype,
                selected.Description,
                selected.DeliveryZoneDisplayName,
                selected.RewardMoney,
                selected.RewardReputation,
                selected.FineAmount,
                ringDurationSeconds));

            return true;
        }

        public bool AnswerRing()
        {
            if (state != CustomerJobCallState.Ringing || currentOffer == null)
            {
                return false;
            }

            StopPhoneClip();
            state = CustomerJobCallState.Offering;
            EventBus.Publish(new JobCallAnsweredEvent(currentOffer.ContractId));
            return true;
        }

        public void DeclineCall()
        {
            if (state == CustomerJobCallState.Idle)
            {
                return;
            }

            string declinedId = currentOffer != null ? currentOffer.ContractId : string.Empty;
            string clientName = currentOffer != null ? currentOffer.ClientName : "ลูกค้า";

            StopPhoneClip();
            PlayPhoneClip(hangupClip, loop: false);

            consecutiveDeclineCount++;
            pendingDelaySeconds = consecutiveDeclineCount >= 2
                ? afterConsecutiveDeclinesDelaySeconds
                : afterDeclineDelaySeconds;
            nextCallReadyTime = -1f;
            currentOffer = null;
            state = CustomerJobCallState.Idle;

            EventBus.Publish(new JobCallEndedEvent(declinedId, accepted: false, missed: false));
            EventBus.Publish(new WorkshopNotificationEvent($"ไม่รับงานจาก {clientName} — รอสายลูกค้ารายถัดไป"));
        }

        public bool AcceptOfferedJob()
        {
            if (state != CustomerJobCallState.Offering || currentOffer == null || workshopController == null)
            {
                return false;
            }

            ContractSO offer = currentOffer;
            consecutiveDeclineCount = 0;
            pendingDelaySeconds = afterCompleteOrCancelDelaySeconds;
            nextCallReadyTime = -1f;
            currentOffer = null;
            state = CustomerJobCallState.Idle;

            bool accepted = workshopController.AcceptContract(offer);
            EventBus.Publish(new JobCallEndedEvent(offer.ContractId, accepted: accepted, missed: false));
            return accepted;
        }

        private void InterruptRingingSilently()
        {
            string id = currentOffer != null ? currentOffer.ContractId : string.Empty;
            StopPhoneClip();
            currentOffer = null;
            state = CustomerJobCallState.Idle;
            nextCallReadyTime = -1f;
            EventBus.Publish(new JobCallEndedEvent(id, accepted: false, missed: false));
        }

        private void HandleRingTimeout()
        {
            string id = currentOffer != null ? currentOffer.ContractId : string.Empty;
            StopPhoneClip();
            PlayPhoneClip(hangupClip, loop: false);
            pendingDelaySeconds = afterDeclineDelaySeconds;
            nextCallReadyTime = -1f;
            currentOffer = null;
            state = CustomerJobCallState.Idle;
            EventBus.Publish(new JobCallEndedEvent(id, accepted: false, missed: true));
        }

        private void OnContractEvaluated(ContractEvaluatedEvent evt)
        {
            pendingDelaySeconds = afterCompleteOrCancelDelaySeconds;
            nextCallReadyTime = -1f;
        }

        private void OnCallbackCallOpened(CallbackCallOpenedEvent evt)
        {
            if (state == CustomerJobCallState.Ringing)
            {
                InterruptRingingSilently();
            }
            nextCallReadyTime = -1f;
        }

        private void RecordOfferedContract(string contractId)
        {
            if (string.IsNullOrEmpty(contractId))
            {
                return;
            }

            lastOfferedId = contractId;
            recentOfferedIds.Remove(contractId);
            recentOfferedIds.Add(contractId);
            while (recentOfferedIds.Count > 2)
            {
                recentOfferedIds.RemoveAt(0);
            }
        }

        private ContractSO SelectNextContract(ContractSO forcedContract)
        {
            if (forcedContract != null)
            {
                return forcedContract;
            }

            ContractCatalogSO catalog = contractManager != null ? contractManager.ContractCatalog : null;
            if (catalog == null || catalog.Count == 0)
            {
                return null;
            }

            List<ContractSO> tier1 = new List<ContractSO>();
            List<ContractSO> tier2 = new List<ContractSO>();
            List<ContractSO> tier3 = new List<ContractSO>();
            List<ContractSO> tier4 = new List<ContractSO>();
            List<ContractSO> tier5 = new List<ContractSO>();

            for (int i = 0; i < catalog.Count; i++)
            {
                ContractSO c = catalog.GetAt(i);
                if (c == null) continue;

                bool completed = contractManager.IsContractCompleted(c.ContractId);
                bool inRecent2 = recentOfferedIds.Contains(c.ContractId);
                bool isImmediatePrev = string.Equals(c.ContractId, lastOfferedId, System.StringComparison.Ordinal);

                if (!completed && !inRecent2) tier1.Add(c);
                else if (!completed && !isImmediatePrev) tier2.Add(c);

                if (!inRecent2) tier3.Add(c);
                else if (!isImmediatePrev) tier4.Add(c);

                tier5.Add(c);
            }

            List<ContractSO> pool = tier1.Count > 0 ? tier1
                : tier2.Count > 0 ? tier2
                : tier3.Count > 0 ? tier3
                : tier4.Count > 0 ? tier4
                : tier5;

            if (pool.Count == 0)
            {
                return null;
            }

            int idx = Random.Range(0, pool.Count);
            return pool[idx];
        }

        private void PlayPhoneClip(AudioClip clip, bool loop)
        {
            if (phoneAudioSource == null || clip == null)
            {
                return;
            }

            phoneAudioSource.Stop();
            phoneAudioSource.clip = clip;
            phoneAudioSource.loop = loop;
            phoneAudioSource.volume = loop ? 0.55f : 0.85f;
            phoneAudioSource.Play();
        }

        private void StopPhoneClip()
        {
            if (phoneAudioSource == null)
            {
                return;
            }

            phoneAudioSource.loop = false;
            phoneAudioSource.Stop();
        }
    }
}
