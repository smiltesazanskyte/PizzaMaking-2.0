using System;
using System.Collections;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

[RequireComponent(typeof(BoxCollider))]
public sealed class PizzaBoxing : MonoBehaviour
{
    [SerializeField] CookPizza oven;
    [SerializeField] GameObject openBox;
    [SerializeField] GameObject closedBox;
    [SerializeField] Transform pizzaSeat;
    [SerializeField] Transform lidHinge;

    const double LidCloseSeconds = 1.2;
    const double CompletionDelaySeconds = 2.0;

    BoxCollider placement;
    Coroutine closing;
    bool occupied;
    Quaternion openLidRotation;

    public event Action Completed;

    void Awake()
    {
        placement = GetComponent<BoxCollider>();
        openLidRotation = lidHinge.localRotation;
    }

    void OnTriggerStay(Collider other)
    {
        var body = other.attachedRigidbody;
        if (occupied || other.isTrigger || body == null || body.gameObject != oven.CookedPizza)
            return;

        var grab = body.GetComponent<XRGrabInteractable>();
        var center = transform.InverseTransformPoint(other.bounds.center);
        if (grab.isSelected || !new Bounds(placement.center, placement.size).Contains(center))
            return;

        occupied = true;
        grab.enabled = false;
        if (!body.isKinematic)
        {
            body.linearVelocity = Vector3.zero;
            body.angularVelocity = Vector3.zero;
        }

        body.isKinematic = true;
        body.useGravity = false;
        foreach (var collider in grab.colliders)
            collider.enabled = false;

        body.transform.SetPositionAndRotation(pizzaSeat.position, pizzaSeat.rotation);
        body.position = pizzaSeat.position;
        body.rotation = pizzaSeat.rotation;
        closing = StartCoroutine(CloseBox(body.gameObject));
    }

    IEnumerator CloseBox(GameObject pizza)
    {
        var shutRotation = openLidRotation * Quaternion.AngleAxis(90f, Vector3.up);
        double started = Time.unscaledTimeAsDouble;
        while (Time.unscaledTimeAsDouble - started < LidCloseSeconds)
        {
            float elapsed = (float)((Time.unscaledTimeAsDouble - started) / LidCloseSeconds);
            lidHinge.localRotation = Quaternion.Slerp(openLidRotation, shutRotation,
                Mathf.SmoothStep(0f, 1f, elapsed));
            yield return null;
        }

        lidHinge.localRotation = shutRotation;
        pizza.SetActive(false);
        openBox.SetActive(false);
        closedBox.SetActive(true);

        double showAt = Time.unscaledTimeAsDouble + CompletionDelaySeconds;
        while (Time.unscaledTimeAsDouble < showAt)
            yield return null;

        closing = null;
        Completed?.Invoke();
    }

    public void ResetBox()
    {
        if (closing != null)
            StopCoroutine(closing);
        closing = null;
        occupied = false;
        lidHinge.localRotation = openLidRotation;
        openBox.SetActive(true);
        closedBox.SetActive(false);
    }
}
