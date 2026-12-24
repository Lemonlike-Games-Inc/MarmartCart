using UnityEngine;

/// <summary>
/// Semantic information-channel toggles for the near-cart world HUD.
///
/// These answer:
/// "Should this information be communicated?"
///
/// They do NOT define geometry/color/style.
/// </summary>
[CreateAssetMenu(
    menuName = "Marmart Carts/Player HUD/World HUD Feature Profile",
    fileName = "PlayerWorldHUDFeatureProfile"
)]
public class PlayerWorldHUDFeatureProfile : ScriptableObject
{
    [Header("Hype Information")]
    [SerializeField] private bool showHype = true;
    [SerializeField] private bool showHypeExactValues = false;
    [SerializeField] private bool showSpeedingUpFeedback = true;

    [Header("Drift Risk / Reward")]
    [SerializeField] private bool showDriftRewardPreview = true;
    [SerializeField] private bool showDriftPenaltyPreview = true;

    [Header("Overweight")]
    [Tooltip("The overweight icon at the start of the Hype ring.")]
    [SerializeField] private bool showOverloadSpeedWarning = true;

    [Header("Checkout / Streak Information")]
    [SerializeField] private bool showCheckoutStreakEligibility = false;
    [SerializeField] private bool showCheckoutStreakProgress = false;

    public bool ShowHype => showHype;
    public bool ShowHypeExactValues => showHypeExactValues;
    public bool ShowSpeedingUpFeedback => showSpeedingUpFeedback;

    public bool ShowDriftRewardPreview => showDriftRewardPreview;
    public bool ShowDriftPenaltyPreview => showDriftPenaltyPreview;

    public bool ShowOverloadSpeedWarning => showOverloadSpeedWarning;

    public bool ShowCheckoutStreakEligibility => showCheckoutStreakEligibility;
    public bool ShowCheckoutStreakProgress => showCheckoutStreakProgress;
}
