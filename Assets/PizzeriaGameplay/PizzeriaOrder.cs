using UnityEngine;

public sealed class PizzeriaOrder : MonoBehaviour
{
    [SerializeField] CookPizza oven;
    [SerializeField] PizzaBoxing boxing;
    [SerializeField] PizzaAssembly rawPizza;

    IngredientPortion[] portions;

    void Awake() => portions = FindObjectsByType<IngredientPortion>();

    public void ResetOrder()
    {
        boxing.ResetBox();
        oven.ResetOven();
        foreach (var portion in portions)
            portion.ResetForOrder();
        rawPizza.ResetPizza();
        Physics.SyncTransforms();
    }
}
