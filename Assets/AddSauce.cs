using UnityEngine;

public class AddSauce : MonoBehaviour
{
    public GameObject sauceLayer;
    public GameObject cheeseLayer;
    public GameObject mushroomLayer;
    [SerializeField] GameObject bbqSauceLayer;

    bool HasSauce => (sauceLayer != null && sauceLayer.activeSelf) ||
        (bbqSauceLayer != null && bbqSauceLayer.activeSelf);

    public bool TryApplySauce(PizzaIngredient ingredient)
    {
        if (ingredient != PizzaIngredient.TomatoSauce && ingredient != PizzaIngredient.BBQSauce)
            return false;

        var selected = ingredient == PizzaIngredient.TomatoSauce ? sauceLayer : bbqSauceLayer;
        if (selected == null)
            return false;

        var other = selected == sauceLayer ? bbqSauceLayer : sauceLayer;
        if (other != null)
            other.SetActive(false);
        selected.SetActive(true);
        return true;
    }

    void OnCollisionEnter(Collision collision)
    {
        if (collision.gameObject.name == "Can_01_Open")
            TryApplySauce(PizzaIngredient.TomatoSauce);

        if (collision.gameObject.name == "Cheese Wedge" && HasSauce)
            cheeseLayer.SetActive(true);

        if (collision.gameObject.name == "Mushroom Family" && cheeseLayer.activeSelf)
            mushroomLayer.SetActive(true);
    }
}
