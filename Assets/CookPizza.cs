using System;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

[RequireComponent(typeof(BoxCollider))]
public sealed class CookPizza : MonoBehaviour
{
    [SerializeField] PizzaAssembly rawPizza;
    [SerializeField] Collider rawPizzaCollider;
    [SerializeField] GameObject margherita;
    [SerializeField] GameObject bbqChicken;
    [SerializeField] GameObject hawaiian;

    const double BakeSeconds = 3d;

    BoxCollider ovenZone;
    XRGrabInteractable rawGrab;
    GameObject bakingResult;
    double bakeStarted;
    bool baked;
    bool rejected;
    Pose[] landingPoses;

    public event Action Rejected;
    public GameObject CookedPizza { get; private set; }

    GameObject[] CookedOptions => new[] { margherita, bbqChicken, hawaiian };

    void Awake()
    {
        ovenZone = GetComponent<BoxCollider>();
        rawGrab = rawPizza.GetComponent<XRGrabInteractable>();
        landingPoses = Array.ConvertAll(CookedOptions, pizza =>
            new Pose(pizza.transform.localPosition, pizza.transform.localRotation));
    }

    void OnTriggerStay(Collider other)
    {
        if (baked || other != rawPizzaCollider)
            return;

        var result = ResultFor(rawPizza.Recipe);
        if (rawGrab.isSelected || !PizzaCenterIsInside())
        {
            bakingResult = null;
            rejected = false;
            return;
        }

        if (result == null)
        {
            bakingResult = null;
            if (!rejected)
            {
                rejected = true;
                Rejected?.Invoke();
            }
            return;
        }

        double now = Time.fixedTimeAsDouble;
        if (bakingResult != result)
        {
            bakingResult = result;
            bakeStarted = now;
            return;
        }

        if (now - bakeStarted < BakeSeconds)
            return;

        baked = true;
        rawPizza.gameObject.SetActive(false);
        CookedPizza = result;
        result.SetActive(true);
    }

    void OnTriggerExit(Collider other)
    {
        if (other == rawPizzaCollider)
        {
            bakingResult = null;
            rejected = false;
        }
    }

    public void ResetOven()
    {
        var options = CookedOptions;
        for (int i = 0; i < options.Length; i++)
        {
            var pizza = options[i];
            pizza.SetActive(false);
            pizza.transform.SetLocalPositionAndRotation(landingPoses[i].position, landingPoses[i].rotation);
            var body = pizza.GetComponent<Rigidbody>();
            body.isKinematic = false;
            body.useGravity = true;
            body.linearVelocity = Vector3.zero;
            body.angularVelocity = Vector3.zero;
            var grab = pizza.GetComponent<XRGrabInteractable>();
            foreach (var collider in grab.colliders)
                collider.enabled = true;
            grab.enabled = true;
        }

        CookedPizza = null;
        bakingResult = null;
        baked = false;
        rejected = false;
    }

    void OnDisable()
    {
        bakingResult = null;
    }

    bool PizzaCenterIsInside()
    {
        var localCenter = transform.InverseTransformPoint(rawPizzaCollider.bounds.center);
        return new Bounds(ovenZone.center, ovenZone.size).Contains(localCenter);
    }

    GameObject ResultFor(PizzaRecipe recipe) => recipe switch
    {
        PizzaRecipe.Margherita => margherita,
        PizzaRecipe.BBQChicken => bbqChicken,
        PizzaRecipe.Hawaiian => hawaiian,
        _ => null
    };
}
