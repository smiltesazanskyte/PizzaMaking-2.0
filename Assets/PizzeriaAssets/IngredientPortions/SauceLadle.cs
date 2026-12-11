using UnityEngine;

[RequireComponent(typeof(IngredientPortion))]
public sealed class SauceLadle : MonoBehaviour
{
    [SerializeField] BoxCollider bowlCollider;

    IngredientPortion portion;

    public BoxCollider BowlCollider => bowlCollider;

    void Awake()
    {
        portion = GetComponent<IngredientPortion>();
    }

    void OnTriggerStay(Collider other)
    {
        // Only accept solid contact from the pizza, not its topping placement trigger.
        if (other.isTrigger || !portion.IsInUse)
            return;

        var assembly = other.GetComponentInParent<PizzaAssembly>();
        bool applied;
        if (assembly != null)
            applied = assembly.TryApplySauce(portion.Ingredient);
        else
        {
            var legacyPizza = other.GetComponentInParent<AddSauce>();
            applied = legacyPizza != null && legacyPizza.TryApplySauce(portion.Ingredient);
        }

        if (applied)
            portion.RequestReturnToBin();
    }
}
