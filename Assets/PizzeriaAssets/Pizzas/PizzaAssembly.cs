using System;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

public enum PizzaRecipe
{
    Incomplete,
    Invalid,
    Margherita,
    BBQChicken,
    Hawaiian
}

[RequireComponent(typeof(Rigidbody), typeof(XRGrabInteractable))]
public sealed class PizzaAssembly : MonoBehaviour
{
    [Serializable]
    struct IngredientLayer
    {
        public PizzaIngredient ingredient;
        public GameObject visual;
    }

    [SerializeField] IngredientLayer[] layers;

    const int Tomato = 1 << (int)PizzaIngredient.TomatoSauce;
    const int BBQ = 1 << (int)PizzaIngredient.BBQSauce;
    const int Mozzarella = 1 << (int)PizzaIngredient.Mozzarella;
    const int Margherita = Tomato | Mozzarella | (1 << (int)PizzaIngredient.Basil);
    const int BBQChicken = BBQ | Mozzarella | (1 << (int)PizzaIngredient.Chicken) | (1 << (int)PizzaIngredient.RedOnion);
    const int Hawaiian = Tomato | Mozzarella | (1 << (int)PizzaIngredient.Ham) | (1 << (int)PizzaIngredient.Pineapple);

    Rigidbody body;
    XRGrabInteractable grab;
    int ingredients;
    Pose home;

    public PizzaRecipe Recipe => ingredients switch
    {
        Margherita => PizzaRecipe.Margherita,
        BBQChicken => PizzaRecipe.BBQChicken,
        Hawaiian => PizzaRecipe.Hawaiian,
        _ => IsSubsetOf(Margherita) || IsSubsetOf(BBQChicken) || IsSubsetOf(Hawaiian)
            ? PizzaRecipe.Incomplete
            : PizzaRecipe.Invalid
    };

    public bool HasIngredient(PizzaIngredient ingredient) => (ingredients & Mask(ingredient)) != 0;

    void Awake()
    {
        body = GetComponent<Rigidbody>();
        grab = GetComponent<XRGrabInteractable>();
        home = new Pose(body.position, body.rotation);
    }

    public void ResetPizza()
    {
        gameObject.SetActive(false);
        ingredients = 0;
        foreach (var layer in layers)
            layer.visual.SetActive(false);

        if (!body.isKinematic)
        {
            body.linearVelocity = Vector3.zero;
            body.angularVelocity = Vector3.zero;
        }

        body.isKinematic = true;
        body.useGravity = false;
        transform.SetPositionAndRotation(home.position, home.rotation);
        body.position = home.position;
        body.rotation = home.rotation;
        gameObject.SetActive(true);
    }

    void OnEnable()
    {
        grab.lastSelectExited.AddListener(OnPizzaReleased);
    }

    void OnDisable()
    {
        grab.lastSelectExited.RemoveListener(OnPizzaReleased);
    }

    void OnPizzaReleased(SelectExitEventArgs args)
    {
        // Preserve the authored pose until the first grab, then let the pizza settle naturally.
        body.isKinematic = false;
        body.useGravity = true;
    }

    void OnTriggerStay(Collider other)
    {
        var portion = other.GetComponentInParent<IngredientPortion>();
        if (portion == null || !portion.IsInUse || IsSauce(portion.Ingredient))
            return;

        if (HasIngredient(portion.Ingredient) || TryAddIngredient(portion.Ingredient))
            portion.RequestReturnToBin();
    }

    public bool TryAddIngredient(PizzaIngredient ingredient)
    {
        var bit = Mask(ingredient);
        if (bit == 0 || HasIngredient(ingredient))
            return false;

        var visual = LayerFor(ingredient);
        if (visual == null)
            return false;

        if (IsSauce(ingredient))
        {
            var replaced = LayerFor(ingredient == PizzaIngredient.TomatoSauce
                ? PizzaIngredient.BBQSauce : PizzaIngredient.TomatoSauce);
            if (replaced != null)
                replaced.SetActive(false);
            ingredients &= ~(Tomato | BBQ);
        }

        ingredients |= bit;
        visual.SetActive(true);
        return true;
    }

    public bool TryApplySauce(PizzaIngredient sauce) =>
        IsSauce(sauce) && (HasIngredient(sauce) || TryAddIngredient(sauce));

    GameObject LayerFor(PizzaIngredient ingredient)
    {
        foreach (var layer in layers)
        {
            if (layer.ingredient == ingredient)
                return layer.visual;
        }

        return null;
    }

    bool IsSubsetOf(int recipe) => (ingredients & ~recipe) == 0;

    static bool IsSauce(PizzaIngredient ingredient) =>
        ingredient == PizzaIngredient.TomatoSauce || ingredient == PizzaIngredient.BBQSauce;

    static int Mask(PizzaIngredient ingredient) =>
        (uint)ingredient <= (uint)PizzaIngredient.RedOnion ? 1 << (int)ingredient : 0;
}
