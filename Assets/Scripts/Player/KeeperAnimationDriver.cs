using UnityEngine;

[RequireComponent(typeof(Animator))]
public class KeeperAnimationDriver : MonoBehaviour
{
    Animator anim;
    PlayerController cachedPC;

    static readonly int SpeedHash = Animator.StringToHash("Speed");
    static readonly int IsRunningHash = Animator.StringToHash("IsRunning");
    static readonly int IsNightHash = Animator.StringToHash("IsNight");
    static readonly int HasWeaponHash = Animator.StringToHash("HasWeapon");
    static readonly int IsWorkingHash = Animator.StringToHash("IsWorking");
    static readonly int IsCleaningHash = Animator.StringToHash("IsCleaning");
    static readonly int MeleeSwingHash = Animator.StringToHash("MeleeSwing");
    static readonly int MeleeComboHash = Animator.StringToHash("MeleeCombo");
    static readonly int RecoilHash = Animator.StringToHash("Recoil");

    void Awake()
    {
        anim = GetComponent<Animator>();
    }

    void Update()
    {
        if (anim == null || anim.runtimeAnimatorController == null) return;

        if (cachedPC == null)
            cachedPC = PlayerController.Instance ?? FindFirstObjectByType<PlayerController>();
        if (cachedPC == null) return;

        float rawSpeed = cachedPC.CurrentSpeed;
        bool isMoving = rawSpeed > 0.1f;

        anim.SetFloat(SpeedHash, isMoving ? 1f : 0f);
        anim.SetBool(IsRunningHash, isMoving);

        bool isNight = false;
        if (GameManager.Instance != null)
        {
            var state = GameManager.Instance.CurrentState;
            isNight = state == GameState.Night || state == GameState.Dusk;
        }
        anim.SetBool(IsNightHash, isNight);
        anim.SetBool(HasWeaponHash, isNight);
    }

    public void SetHasWeapon(bool value) => anim?.SetBool(HasWeaponHash, value);
    public void SetWorking(bool value) => anim?.SetBool(IsWorkingHash, value);
    public void SetCleaning(bool value) => anim?.SetBool(IsCleaningHash, value);

    public void TriggerMeleeSwing() => anim?.SetTrigger(MeleeSwingHash);
    public void TriggerMeleeCombo() => anim?.SetTrigger(MeleeComboHash);
    public void TriggerRecoil() => anim?.SetTrigger(RecoilHash);
}
