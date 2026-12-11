using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

[RequireComponent(typeof(DesktopPlayer))]
public sealed class DesktopInteractor : XRBaseInteractor
{
    [SerializeField] float reach = 3f;
    [SerializeField] float carryDistance = 1.55f;

    const float LadleLiftHeight = .13f;
    const float LadleLiftSeconds = .20f;
    const float LadleFollowSeconds = .14f;

    DesktopPlayer player;
    XRBaseInteractable aimed;
    float heldDistance;
    Quaternion carryRotation;
    XRGrabInteractable liftingLadle;
    Vector3 ladleBowlOffset;
    Pose ladlePickupPose;
    float ladlePickupTime;

    public override bool isSelectActive => hasSelection;

    public override bool CanSelect(IXRSelectInteractable interactable) =>
        !hasSelection || IsSelecting(interactable);

    public override XRBaseInteractable.MovementType? selectedInteractableMovementTypeOverride =>
        XRBaseInteractable.MovementType.VelocityTracking;

    protected override void Awake()
    {
        base.Awake();
        player = GetComponent<DesktopPlayer>();
    }

    protected override void OnDisable()
    {
        aimed = null;
        base.OnDisable();
    }

    public override void GetValidTargets(List<IXRInteractable> targets)
    {
        targets.Clear();
        if (!PizzeriaPanels.IsModalOpen && !player.IsLookMode && aimed != null && aimed.isActiveAndEnabled)
            targets.Add(aimed);
    }

    void LateUpdate()
    {
        if (PizzeriaPanels.IsModalOpen)
        {
            aimed = null;
            return;
        }

        if (player.CancelPressed && hasSelection)
        {
            ReleaseSelection();
            return;
        }

        var holding = firstInteractableSelected as XRGrabInteractable;
        if (holding != liftingLadle)
            liftingLadle = null;

        if (!Application.isFocused || (player.IsLookMode ? holding == null : !player.PointerInView))
        {
            aimed = null;
            return;
        }

        var ray = player.IsLookMode
            ? player.View.ViewportPointToRay(new Vector3(.5f, .5f))
            : player.View.ScreenPointToRay(player.PointerPosition);
        aimed = null;
        float obstructionDistance = reach;
        foreach (var hit in Physics.RaycastAll(ray, reach, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
        {
            var target = hit.collider.GetComponentInParent<XRBaseInteractable>();
            if (hit.collider.transform.IsChildOf(transform) || (holding != null && target == holding))
                continue;
            if (hit.distance < obstructionDistance)
            {
                obstructionDistance = hit.distance;
                if (!player.IsLookMode)
                    aimed = target;
            }
        }

        if (holding != null)
        {
            if (!player.IsLookMode)
            {
                var scroll = player.ScrollDelta;
                heldDistance = Mathf.Clamp(heldDistance + Mathf.Clamp(scroll, -1f, 1f) * .1f, .65f, reach);
            }
            UpdateAttach(ray, obstructionDistance);
        }

        if (!player.SelectPressed && !player.UsePressed)
            return;

        if (hasSelection)
        {
            if (player.SelectPressed || holding == null)
                ReleaseSelection();
            return;
        }

        if (aimed == null || !aimed.isActiveAndEnabled || !interactionManager.IsRegistered((IXRInteractable)aimed) ||
            !interactionManager.IsSelectPossible(this, aimed))
            return;

        if (aimed is XRGrabInteractable grab)
        {
            if (!player.SelectPressed)
                return;
            StartDesktopGrab(grab, ray, obstructionDistance);
        }

        var targetToSelect = (IXRSelectInteractable)aimed;
        interactionManager.SelectEnter(this, targetToSelect);
        if (IsSelecting(targetToSelect) && !(targetToSelect is XRGrabInteractable) &&
            aimed.selectExited.GetPersistentEventCount() == 0)
            interactionManager.SelectExit(this, targetToSelect);
    }

    void StartDesktopGrab(XRGrabInteractable grab, Ray ray, float hitDistance)
    {
        var grip = grab.GetAttachTransform(this);
        heldDistance = Mathf.Clamp(hitDistance + .15f, .65f, carryDistance);
        carryRotation = Quaternion.Inverse(player.transform.rotation) * grip.rotation;

        if (grab.TryGetComponent<SauceLadle>(out var ladle) && ladle.BowlCollider != null)
        {
            liftingLadle = grab;
            ladleBowlOffset = Quaternion.Inverse(grip.rotation) * (ladle.BowlCollider.bounds.center - grip.position);
            ladlePickupPose = new Pose(grip.position, grip.rotation);
            ladlePickupTime = Time.time;
        }

        UpdateAttach(ray, reach);
    }

    void UpdateAttach(Ray ray, float obstructionDistance)
    {
        var distance = Mathf.Max(.05f, Mathf.Min(heldDistance, obstructionDistance - .08f));
        var position = ray.GetPoint(distance);
        var rotation = player.transform.rotation * carryRotation;
        if (liftingLadle != null)
        {
            // Lift the bowl past the bin rim before pulling it across the prep station.
            // Offset the XRI handle target so the Desktop pointer aims the bowl.
            float elapsed = Time.time - ladlePickupTime;
            var raised = ladlePickupPose.position + Vector3.up * LadleLiftHeight;
            float lift = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / LadleLiftSeconds));
            float follow = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((elapsed - LadleLiftSeconds) / LadleFollowSeconds));
            position = Vector3.Lerp(Vector3.Lerp(ladlePickupPose.position, raised, lift),
                position - rotation * ladleBowlOffset, follow);
            rotation = Quaternion.Slerp(ladlePickupPose.rotation, rotation, follow);
        }

        attachTransform.SetPositionAndRotation(position, rotation);
    }

    void ReleaseSelection()
    {
        var selected = firstInteractableSelected;
        if (!(selected is XRGrabInteractable grab))
        {
            interactionManager.SelectExit(this, selected);
            return;
        }

        // XRI samples these scales during SelectExit. Keep throws available for VR.
        var speed = grab.throwVelocityScale;
        var spin = grab.throwAngularVelocityScale;
        try
        {
            grab.throwVelocityScale = 0f;
            grab.throwAngularVelocityScale = 0f;
            interactionManager.SelectExit(this, selected);
        }
        finally
        {
            if (grab != null)
            {
                grab.throwVelocityScale = speed;
                grab.throwAngularVelocityScale = spin;
            }
        }
    }

    void OnGUI()
    {
        if (PizzeriaPanels.IsModalOpen)
            return;

        if (!player.PointerInView || player.IsLookMode)
            return;

        string prompt;
        if (firstInteractableSelected is XRGrabInteractable)
            prompt = "Click to place · Scroll for depth · Esc to release";
        else if (hasSelection)
            prompt = "Click or Esc to close";
        else if (aimed != null && aimed.isActiveAndEnabled && interactionManager.IsSelectPossible(this, aimed))
            prompt = aimed is XRGrabInteractable ? "Pick up " + aimed.name : "Use " + aimed.name;
        else
            return;

        var pointer = player.PointerPosition;
        var content = new GUIContent(prompt);
        var width = Mathf.Min(GUI.skin.label.CalcSize(content).x + 20f, Screen.width);
        var position = new Rect(Mathf.Clamp(pointer.x + 16f, 0f, Screen.width - width),
            Mathf.Clamp(Screen.height - pointer.y + 16f, 0f, Mathf.Max(0f, Screen.height - 26f)),
            width, 26f);
        GUI.Box(position, GUIContent.none);
        GUI.Label(new Rect(position.x + 9f, position.y + 2f, position.width - 18f, 22f), content);
    }
}
