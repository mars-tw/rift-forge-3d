using UnityEngine;

namespace RiftForge
{
    /// <summary>
    /// Drives an imported Quaternius skeleton through the Mecanim controller built by
    /// <c>RiftAnimatorSetup</c>. Combat rules still own hit timing; this component only maps
    /// rule events to animator states and keeps the slash impact frame on the rule's impact time.
    /// </summary>
    public sealed class RiftCharacter : MonoBehaviour
    {
        public const string ControllerFolder = "Characters/Animation/";
        public const string BaseControllerName = "RiftCharacter";
        public static readonly string[] RequiredStates = { "Idle", "Run", "Roll", "SwordSlash", "RecieveHit", "Death", "Victory" };

        /// <summary>Normalized SwordSlash impact frame: the right fist's peak speed is frame 10 of 25 in the source clip.</summary>
        public const float SlashImpactNormalized = 0.4f;
        /// <summary>Roll playback length, close to the dodge's 0.4 second invulnerability window.</summary>
        public const float RollSeconds = 0.42f;
        public const float RunThreshold = 0.4f;

        public static readonly int SpeedId = Animator.StringToHash("Speed");
        public static readonly int RunSpeedId = Animator.StringToHash("RunSpeed");
        public static readonly int SlashSpeedId = Animator.StringToHash("SlashSpeed");
        public static readonly int RollSpeedId = Animator.StringToHash("RollSpeed");
        public static readonly int SlashId = Animator.StringToHash("Slash");
        public static readonly int RollId = Animator.StringToHash("Roll");
        public static readonly int HitId = Animator.StringToHash("Hit");
        public static readonly int DeadId = Animator.StringToHash("Dead");
        public static readonly int VictoryId = Animator.StringToHash("Victory");

        private Animator animator;
        private float slashLength = 1.0416667f;
        private float rollLength = 0.9166667f;
        private float slashClock;
        private float slashWindup = 0.06f;
        private float slashRecovery = 0.31f;
        private bool slashActive;
        private int slashStartFrame = -1;
        private bool frozen;
        private Vector3 lastPosition;
        private bool hasLastPosition;

        public Animator Animator => animator;
        public int ClipCount => animator == null || animator.runtimeAnimatorController == null ? 0 : animator.runtimeAnimatorController.animationClips.Length;
        public bool IsSlashing => slashActive;
        /// <summary>True while a slash has started but not yet reached its impact frame.</summary>
        public bool InSlashWindup => slashActive && slashClock < slashWindup;
        public bool IsFrozen => frozen;

        public static RuntimeAnimatorController LoadController(string resource)
        {
            var controller = Resources.Load<RuntimeAnimatorController>(ControllerFolder + resource);
            if (controller == null) controller = Resources.Load<RuntimeAnimatorController>(ControllerFolder + BaseControllerName);
            if (controller == null) throw new System.InvalidOperationException("Missing character AnimatorController for " + resource);
            return controller;
        }

        public void Initialize(RuntimeAnimatorController controller)
        {
            animator = GetComponent<Animator>();
            if (animator == null) animator = gameObject.AddComponent<Animator>();
            animator.runtimeAnimatorController = controller;
            animator.applyRootMotion = false;
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            animator.updateMode = AnimatorUpdateMode.Normal;
            foreach (var clip in controller.animationClips)
            {
                if (clip.name.EndsWith("SwordSlash")) slashLength = clip.length;
                if (clip.name.EndsWith("Roll")) rollLength = clip.length;
            }
            animator.SetFloat(RollSpeedId, rollLength / RollSeconds);
            animator.SetFloat(RunSpeedId, 1f);
            animator.SetFloat(SlashSpeedId, 1f);
            animator.Play("Idle", 0, 0f);
            animator.Update(0f);
            lastPosition = transform.position;
            hasLastPosition = true;
        }

        public bool HasState(string state) => animator != null && animator.HasState(0, Animator.StringToHash("Base Layer." + state));

        /// <summary>The state that is playing, or the destination while a cross-fade is in progress.</summary>
        public AnimatorStateInfo ActiveState
        {
            get
            {
                if (animator == null) return default;
                return animator.IsInTransition(0) ? animator.GetNextAnimatorStateInfo(0) : animator.GetCurrentAnimatorStateInfo(0);
            }
        }

        public bool IsInState(string state) => animator != null && ActiveState.IsName(state);

        public bool DeathFinished
        {
            get
            {
                if (animator == null) return true;
                if (animator.IsInTransition(0)) return false;
                var info = animator.GetCurrentAnimatorStateInfo(0);
                return info.IsName("Death") && info.normalizedTime >= 1f;
            }
        }

        public Transform FindBone(string boneName)
        {
            foreach (var t in GetComponentsInChildren<Transform>(true)) if (t.name == boneName) return t;
            return null;
        }

        /// <summary>Starts SwordSlash so its impact frame lands exactly when the rule resolves the strike.</summary>
        public void BeginSlash(float windupSeconds, float recoverySeconds)
        {
            if (animator == null) return;
            slashWindup = Mathf.Max(0.02f, windupSeconds);
            slashRecovery = Mathf.Max(0.05f, recoverySeconds);
            slashClock = 0f;
            slashActive = true;
            slashStartFrame = Time.frameCount;
            animator.SetFloat(SlashSpeedId, SlashImpactNormalized * slashLength / slashWindup);
            ClearActionTriggers();
            animator.SetTrigger(SlashId);
        }

        public void CancelSlash() => slashActive = false;

        public void PlayRoll()
        {
            if (animator == null) return;
            slashActive = false;
            ClearActionTriggers();
            animator.SetTrigger(RollId);
        }

        /// <summary>Hurt reaction. A windup that has not reached impact keeps its pose so the attack stays readable.</summary>
        public void PlayHit()
        {
            if (animator == null || InSlashWindup) return;
            slashActive = false;
            ClearActionTriggers();
            animator.SetTrigger(HitId);
        }

        public void SetDead(bool dead)
        {
            if (animator == null) return;
            if (dead) { slashActive = false; ClearActionTriggers(); }
            animator.SetBool(DeadId, dead);
        }

        public void SetVictory(bool victory)
        {
            if (animator == null) return;
            animator.SetBool(VictoryId, victory);
        }

        public void SetFrozen(bool value)
        {
            frozen = value;
            if (animator != null) animator.speed = value ? 0f : 1f;
        }

        public void ResetActions()
        {
            if (animator == null) return;
            slashActive = false;
            ClearActionTriggers();
            animator.SetBool(DeadId, false);
            animator.SetBool(VictoryId, false);
        }

        /// <summary>Poses one authored clip at a normalized time (inspection/tests only; gameplay uses the state machine).</summary>
        public void SampleAt(string action, float phase)
        {
            if (animator == null || !HasState(action)) return;
            animator.Play(action, 0, Mathf.Clamp01(phase));
            animator.Update(0f);
        }

        private void ClearActionTriggers()
        {
            animator.ResetTrigger(SlashId);
            animator.ResetTrigger(RollId);
            animator.ResetTrigger(HitId);
        }

        private void Update()
        {
            if (animator == null || frozen) return;
            float dt = Time.deltaTime;
            Vector3 position = transform.position;
            if (hasLastPosition && dt > 0f)
            {
                Vector3 moved = position - lastPosition;
                moved.y = 0f;
                float speed = moved.magnitude / dt;
                animator.SetFloat(SpeedId, speed);
                animator.SetFloat(RunSpeedId, Mathf.Clamp(speed / 4.5f, 0.7f, 1.6f));
            }
            lastPosition = position;
            hasLastPosition = true;

            if (!slashActive || Time.frameCount == slashStartFrame) return;
            slashClock += dt;
            if (slashClock < slashWindup)
                animator.SetFloat(SlashSpeedId, SlashImpactNormalized * slashLength / slashWindup);
            else if (slashClock < slashWindup + slashRecovery)
                animator.SetFloat(SlashSpeedId, (1f - SlashImpactNormalized) * slashLength / slashRecovery);
            else
                slashActive = false;
        }
    }
}
