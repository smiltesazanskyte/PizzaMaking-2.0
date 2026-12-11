using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

public enum PizzaIngredient
{
    TomatoSauce,
    BBQSauce,
    Mozzarella,
    Basil,
    Chicken,
    Ham,
    Pineapple,
    RedOnion
}

[RequireComponent(typeof(Rigidbody), typeof(XRGrabInteractable))]
public sealed class IngredientPortion : MonoBehaviour
{
    [SerializeField] PizzaIngredient ingredient;
    [SerializeField, Min(1f)] float returnDelay = 15f;

    XRGrabInteractable grab;
    Rigidbody body;
    Pose home;
    float returnAt = float.PositiveInfinity;
    bool returnRequested;
    bool returnPending;

    public PizzaIngredient Ingredient => ingredient;
    public bool IsInUse => !returnRequested && !returnPending && (grab.isSelected || !body.isKinematic);

    void Awake()
    {
        body = GetComponent<Rigidbody>();
        grab = GetComponent<XRGrabInteractable>();
        home = new Pose(body.position, body.rotation);
    }

    void OnEnable()
    {
        grab.firstSelectEntered.AddListener(OnPickedUp);
        grab.lastSelectExited.AddListener(OnReleased);
    }

    void OnDisable()
    {
        grab.firstSelectEntered.RemoveListener(OnPickedUp);
        grab.lastSelectExited.RemoveListener(OnReleased);
    }

    void OnPickedUp(SelectEnterEventArgs args)
    {
        returnAt = float.PositiveInfinity;
    }

    void OnReleased(SelectExitEventArgs args)
    {
        // XRI restores the bin Rigidbody settings on release. Let the portion land before returning it.
        body.isKinematic = false;
        body.useGravity = true;
        body.linearVelocity = Vector3.zero;
        body.angularVelocity = Vector3.zero;
        returnAt = Time.time + returnDelay;
    }

    void Update()
    {
        if (returnRequested || returnPending || grab.isSelected || (Time.time < returnAt && body.position.y >= home.position.y - 2f))
            return;

        ReturnToBin();
    }

    public void RequestReturnToBin()
    {
        if (!returnPending)
            returnRequested = true;
    }

    void LateUpdate()
    {
        if (returnPending)
        {
            if (!grab.isSelected)
            {
                ReturnToBin();
                returnPending = false;
            }
            return;
        }

        if (!returnRequested)
            return;

        // Allow XRI to finish dropping before restoring the parked pose on the next frame.
        returnRequested = false;
        returnPending = true;
        if (grab.isSelected)
            grab.interactionManager.SelectExit(grab.interactorsSelecting[0], grab);
    }

    public void ResetForOrder()
    {
        gameObject.SetActive(false);
        returnRequested = false;
        returnPending = false;
        ReturnToBin();
        transform.SetPositionAndRotation(home.position, home.rotation);
        gameObject.SetActive(true);
    }

    public void ReturnToBin()
    {
        if (grab.isSelected)
            return;

        if (!body.isKinematic)
        {
            body.linearVelocity = Vector3.zero;
            body.angularVelocity = Vector3.zero;
        }
        body.isKinematic = true;
        body.useGravity = false;
        body.position = home.position;
        body.rotation = home.rotation;
        returnAt = float.PositiveInfinity;
    }
}
