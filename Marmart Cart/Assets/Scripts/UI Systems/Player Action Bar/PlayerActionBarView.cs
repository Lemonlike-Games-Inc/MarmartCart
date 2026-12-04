using UnityEngine;

/// <summary>What one player's action bar shows. Filled by PlayerActionBarPresenter.</summary>
public struct ActionBarDisplay
{
    public bool HasPowerup;
    public bool HasAbility;
    public bool AbilityLoaded;
    public bool AbilityCharging;
    public AbilitySampleTier AbilityTier;
    public HandSlotId Equipped;

    /// <summary>The scene has Emergency Cart Delivery for this player: the Emergency card shows.</summary>
    public bool HasEmergency;

    public bool EmergencyCooling;

    /// <summary>Usable right now. Off cooldown and not ready = locked (greyed out).</summary>
    public bool EmergencyReady;
}

/// <summary>
/// One player's action bar at the bottom of their view: the Powerup card, the
/// Ability card, the swap hint between them, and the Emergency card (Emergency
/// Cart Delivery) to their right. Lives on the root of Player Action Bar Base
/// and its per-player variants, which hold the look and placement. It only
/// displays what PlayerActionBarPresenter gives it.
///
/// Pick a Preview State in Prefab Mode to see the bar in that state, with the
/// icons and prompts authored on the cards. The presenter sets everything again
/// at runtime.
/// </summary>
[DisallowMultipleComponent]
[RequireComponent(typeof(RectTransform))]
public sealed class PlayerActionBarView : MonoBehaviour
{
    public enum PreviewState
    {
        PowerupEquippedAbilityCharging,
        BothLoadedAbilityEquipped,
        BothLoadedPowerupEquipped,
        AbilityChargingNoPowerup,
        PowerupOnlyNoAbility
    }

    public enum EmergencyPreviewState
    {
        Hidden,
        CoolingDown,
        Locked,
        Ready
    }

    [Header("Parts")]
    [Tooltip("Holds the cards. Shifted sideways so a lone Powerup card sits in the middle when the player has no Ability.")]
    [SerializeField] private RectTransform cardRow;

    [SerializeField] private ActionBarCardView powerupCard;
    [SerializeField] private ActionBarCardView abilityCard;

    [Tooltip(
        "Emergency Cart Delivery card, right of the Ability card. With no Ability card it moves " +
        "next to the Powerup card. Hidden in a scene without an EmergencyCartDeliverySystem.")]
    [SerializeField] private ActionBarCardView emergencyCard;

    [Tooltip("LB and arrow between the cards. Shown only when both are loaded, the only time a swap does anything.")]
    [SerializeField] private GameObject swapHint;

    [Header("Equipped Card")]
    [Tooltip("Scale of the equipped card. Only the equipped card shows its prompts.")]
    [Min(0.1f)]
    [SerializeField] private float equippedScale = 1f;

    [Tooltip("Scale of every card that is not equipped.")]
    [Min(0.1f)]
    [SerializeField] private float otherScale = 0.7f;

    [Tooltip("Seconds to grow or shrink when the equipped card changes.")]
    [Min(0f)]
    [SerializeField] private float resizeSeconds = 0.12f;

    [Header("Ability Ready Pop")]
    [Min(1f)]
    [SerializeField] private float readyPopScale = 1.25f;

    [Min(0.01f)]
    [SerializeField] private float readyPopSeconds = 0.3f;

    [Header("Emergency Card")]
    [Tooltip("Button prompt on the Emergency card while it is usable.")]
    [SerializeField] private Sprite emergencyPromptSprite;

    [Tooltip("Scale of the Emergency card while it is usable.")]
    [Min(0.1f)]
    [SerializeField] private float emergencyReadyScale = 0.85f;

    [Tooltip("Scale of the Emergency card while it is cooling down or locked: small, out of the way.")]
    [Min(0.1f)]
    [SerializeField] private float emergencyIdleScale = 0.35f;

    [Tooltip("The Emergency card's own colours: a black card. It belongs to no Sample tier.")]
    [SerializeField]
    private ActionBarCardStyle emergencyStyle = new ActionBarCardStyle(
        new Color(0.03f, 0.03f, 0.04f),
        new Color(0.11f, 0.11f, 0.13f),
        new Color(1f, 1f, 1f, 0.22f),
        ActionBarCardMotion.None);

    [Header("Card Styles")]
    [SerializeField]
    private ActionBarCardStyle powerupStyle = new ActionBarCardStyle(
        Color.white, new Color(0.97f, 0.94f, 0.86f), Color.clear, ActionBarCardMotion.None);

    [Tooltip("Colours and motion of the Ability card per Sample tier. Shared with the Ability pick.")]
    [SerializeField] private AbilityTierStyleProfile tierStyles;

    [Tooltip("Effect timings shared by every card on this bar.")]
    [SerializeField] private ActionBarCardTimings cardTimings = new ActionBarCardTimings();

    [Header("Editor Preview (Prefab Mode only)")]
    [SerializeField] private PreviewState previewState = PreviewState.PowerupEquippedAbilityCharging;
    [SerializeField] private AbilitySampleTier previewAbilityTier = AbilitySampleTier.Gold;

    [Range(0f, 1f)]
    [SerializeField] private float previewChargeProgress = 0.6f;

    [Min(0f)]
    [SerializeField] private float previewSecondsLeft = 12f;

    [SerializeField] private EmergencyPreviewState previewEmergency = EmergencyPreviewState.Hidden;

    private RectTransform rectTransform;
    private bool emergencyHomeCached;
    private float emergencyHomeX;

    public RectTransform RectTransform
    {
        get
        {
            if (rectTransform == null) rectTransform = (RectTransform)transform;
            return rectTransform;
        }
    }

    public void SetIcons(Sprite powerupIcon, Sprite abilityIcon)
    {
        if (powerupCard != null) powerupCard.SetIcon(powerupIcon);
        if (abilityCard != null) abilityCard.SetIcon(abilityIcon);
    }

    /// <summary>Prompt sprite for the equipped item. Only the equipped card shows it.</summary>
    public void SetPrompt(int index, Sprite sprite)
    {
        if (powerupCard != null) powerupCard.SetPrompt(index, sprite);
        if (abilityCard != null) abilityCard.SetPrompt(index, sprite);
    }

    public void Display(in ActionBarDisplay display, bool animate)
    {
        bool powerupEquipped = display.HasPowerup && display.Equipped == HandSlotId.Map;
        bool abilityEquipped = display.AbilityLoaded && display.Equipped == HandSlotId.Ability;

        if (powerupCard != null)
        {
            powerupCard.SetVisible(true);
            powerupCard.Display(powerupStyle, cardTimings, !display.HasPowerup, false, powerupEquipped, animate);
            powerupCard.SetTargetScale(powerupEquipped ? equippedScale : otherScale, resizeSeconds, animate);
        }

        if (abilityCard != null)
        {
            abilityCard.SetVisible(display.HasAbility);

            if (display.HasAbility)
            {
                abilityCard.Display(
                    GetTierStyle(display.AbilityTier),
                    cardTimings,
                    false,
                    display.AbilityCharging,
                    abilityEquipped,
                    animate);
                abilityCard.SetTargetScale(abilityEquipped ? equippedScale : otherScale, resizeSeconds, animate);
            }
        }

        bool showEmergency = display.HasEmergency && emergencyCard != null;

        if (emergencyCard != null) emergencyCard.SetVisible(showEmergency);

        if (showEmergency)
        {
            PlaceEmergencyCard(display.HasAbility);

            // Usable = the "equipped" look: prompt, outline and glow ask for the press.
            // One prompt, in the middle slot, so it sits over the card's centre.
            int middleSlot = PlayerActionBarProfile.PromptSlotCount / 2;

            for (int i = 0; i < PlayerActionBarProfile.PromptSlotCount; i++)
            {
                emergencyCard.SetPrompt(i, i == middleSlot ? emergencyPromptSprite : null);
            }

            emergencyCard.Display(
                emergencyStyle,
                cardTimings,
                false,
                display.EmergencyCooling,
                display.EmergencyReady,
                animate);
            emergencyCard.SetLocked(!display.EmergencyCooling && !display.EmergencyReady);
            emergencyCard.SetTargetScale(
                display.EmergencyReady ? emergencyReadyScale : emergencyIdleScale,
                resizeSeconds,
                animate);
        }

        if (swapHint != null)
        {
            bool showSwap = display.HasPowerup && display.AbilityLoaded;
            if (swapHint.activeSelf != showSwap) swapHint.SetActive(showSwap);
        }

        if (cardRow != null)
        {
            float shift = 0f;

            // No Ability card: centre the lone Powerup card, or the Powerup and Emergency pair.
            if (!display.HasAbility && powerupCard != null)
            {
                float powerupX = ((RectTransform)powerupCard.transform).anchoredPosition.x;

                shift = showEmergency
                    ? -(powerupX + ((RectTransform)emergencyCard.transform).anchoredPosition.x) * 0.5f
                    : -powerupX;
            }

            cardRow.anchoredPosition = new Vector2(shift, cardRow.anchoredPosition.y);
        }
    }

    public void SetAbilityCharge(float progress01, float secondsLeft)
    {
        if (abilityCard != null) abilityCard.SetCharge(progress01, secondsLeft);
    }

    public void PlayAbilityReadyPop()
    {
        if (abilityCard != null) abilityCard.PlayReady(readyPopScale, readyPopSeconds);
    }

    public void SetEmergencyCooldown(float progress01, float secondsLeft)
    {
        if (emergencyCard != null) emergencyCard.SetCharge(progress01, secondsLeft);
    }

    public void PlayEmergencyReadyPop()
    {
        if (emergencyCard != null) emergencyCard.PlayReady(readyPopScale, readyPopSeconds);
    }

    // Authored right of the Ability card. With no Ability card it keeps the same
    // gap, but to the Powerup card. Play Mode only, so a preview never moves the
    // authored position in the prefab.
    private void PlaceEmergencyCard(bool hasAbility)
    {
        if (!Application.isPlaying) return;

        RectTransform rect = (RectTransform)emergencyCard.transform;

        if (!emergencyHomeCached)
        {
            emergencyHomeCached = true;
            emergencyHomeX = rect.anchoredPosition.x;
        }

        float x = emergencyHomeX;

        if (!hasAbility && abilityCard != null && powerupCard != null)
        {
            x -= ((RectTransform)abilityCard.transform).anchoredPosition.x -
                 ((RectTransform)powerupCard.transform).anchoredPosition.x;
        }

        rect.anchoredPosition = new Vector2(x, rect.anchoredPosition.y);
    }

    private ActionBarCardStyle GetTierStyle(AbilitySampleTier tier)
    {
        return tierStyles != null ? tierStyles.Get(tier) : powerupStyle;
    }

#if UNITY_EDITOR
    private void OnValidate()
    {
        if (Application.isPlaying) return;

        UnityEditor.EditorApplication.delayCall -= ApplyPreview;
        UnityEditor.EditorApplication.delayCall += ApplyPreview;
    }

    private void ApplyPreview()
    {
        // Only in Prefab Mode or a scene; never on the prefab asset itself.
        if (this == null || Application.isPlaying || !gameObject.scene.IsValid()) return;

        ActionBarDisplay display = new ActionBarDisplay { AbilityTier = previewAbilityTier };

        switch (previewState)
        {
            case PreviewState.PowerupEquippedAbilityCharging:
                display.HasPowerup = true;
                display.HasAbility = true;
                display.AbilityCharging = true;
                display.Equipped = HandSlotId.Map;
                break;

            case PreviewState.BothLoadedAbilityEquipped:
                display.HasPowerup = true;
                display.HasAbility = true;
                display.AbilityLoaded = true;
                display.Equipped = HandSlotId.Ability;
                break;

            case PreviewState.BothLoadedPowerupEquipped:
                display.HasPowerup = true;
                display.HasAbility = true;
                display.AbilityLoaded = true;
                display.Equipped = HandSlotId.Map;
                break;

            case PreviewState.AbilityChargingNoPowerup:
                display.HasAbility = true;
                display.AbilityCharging = true;
                display.Equipped = HandSlotId.None;
                break;

            case PreviewState.PowerupOnlyNoAbility:
                display.HasPowerup = true;
                display.Equipped = HandSlotId.Map;
                break;
        }

        display.HasEmergency = previewEmergency != EmergencyPreviewState.Hidden;
        display.EmergencyCooling = previewEmergency == EmergencyPreviewState.CoolingDown;
        display.EmergencyReady = previewEmergency == EmergencyPreviewState.Ready;

        Display(display, false);

        if (display.AbilityCharging) SetAbilityCharge(previewChargeProgress, previewSecondsLeft);
        if (display.EmergencyCooling) SetEmergencyCooldown(previewChargeProgress, previewSecondsLeft);
    }
#endif
}
