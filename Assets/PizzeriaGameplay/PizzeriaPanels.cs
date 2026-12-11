using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.XR;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Filtering;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;
using UnityEngine.XR.Interaction.Toolkit.UI;

public sealed class PizzeriaPanels : MonoBehaviour, IXRSelectFilter
{
    [SerializeField] PizzeriaOrder order;
    [SerializeField] CookPizza oven;
    [SerializeField] PizzaBoxing boxing;
    [SerializeField] GameObject welcome;
    [SerializeField] GameObject recipe;
    [SerializeField] GameObject invalid;
    [SerializeField] GameObject complete;
    [SerializeField] Camera desktopCamera;
    [SerializeField] Camera xrCamera;
    [SerializeField] GameObject xrLocomotion;
    [SerializeField] Material xrPosterMaterial;

    const float CompletionFadeSeconds = .35f;

    Canvas canvas;
    CanvasGroup completionGroup;
    Coroutine completionFade;
    GraphicRaycaster desktopRaycaster;
    TrackedDeviceGraphicRaycaster xrRaycaster;
    XRInteractionManager manager;
    GameObject current;
    float previousTimeScale;
    bool locomotionWasActive;
    bool worldSpace;
    bool placeAfterTrackingStarts;
    Graphic[] posterGraphics;
    XRUIInputModule uiInput;

    static PizzeriaPanels activePanels;

    public static bool IsModalOpen { get; private set; }
    public bool canProcess => IsModalOpen;
    public bool Process(IXRSelectInteractor interactor, IXRSelectInteractable interactable) => !IsModalOpen;

    void Awake()
    {
        activePanels = this;
        canvas = GetComponent<Canvas>();
        posterGraphics = GetComponentsInChildren<Graphic>(true);
        completionGroup = complete.GetComponent<CanvasGroup>();
        desktopRaycaster = GetComponent<GraphicRaycaster>();
        xrRaycaster = GetComponent<TrackedDeviceGraphicRaycaster>();
    }

    void Start()
    {
        manager = FindAnyObjectByType<XRInteractionManager>();
        uiInput = FindAnyObjectByType<XRUIInputModule>();
        if (manager != null)
            manager.selectFilters.Add(this);
        oven.Rejected += ShowInvalid;
        boxing.Completed += ShowComplete;
        Show(welcome);
    }

    void OnDestroy()
    {
        if (manager != null)
            manager.selectFilters.Remove(this);
        oven.Rejected -= ShowInvalid;
        boxing.Completed -= ShowComplete;
        ResumeGameplay();
        if (activePanels == this)
            activePanels = null;
    }

    void LateUpdate()
    {
        bool useXR = xrCamera.isActiveAndEnabled && !desktopCamera.isActiveAndEnabled;
        if (worldSpace != useXR)
            ConfigureCanvas(useXR);

        if (useXR && current != null && placeAfterTrackingStarts && HeadIsTracked())
        {
            PlaceXRPanel();
            placeAfterTrackingStarts = false;
        }
    }

    public void StartGame() => Show(null);

    public void ShowRecipe(SelectEnterEventArgs args)
    {
        if (!IsModalOpen)
            Show(recipe);
    }

    public void CloseRecipe() => Show(null);

    public static void CloseDesktopRecipe()
    {
        if (activePanels != null && activePanels.current == activePanels.recipe)
            activePanels.CloseRecipe();
    }

    public void TryAgain() => ResetOrder();
    public void CookAnother() => ResetOrder();

    void ShowInvalid() => Show(invalid);
    void ShowComplete()
    {
        completionGroup.alpha = 0f;
        completionGroup.interactable = false;
        completionGroup.blocksRaycasts = false;
        Show(complete);
        completionFade = StartCoroutine(FadeCompletion());
    }

    IEnumerator FadeCompletion()
    {
        double started = Time.unscaledTimeAsDouble;
        while (Time.unscaledTimeAsDouble - started < CompletionFadeSeconds)
        {
            completionGroup.alpha = (float)((Time.unscaledTimeAsDouble - started) / CompletionFadeSeconds);
            yield return null;
        }

        completionGroup.alpha = 1f;
        completionGroup.interactable = true;
        completionGroup.blocksRaycasts = true;
        completionFade = null;
    }

    void ResetOrder()
    {
        order.ResetOrder();
        Show(null);
    }

    void Show(GameObject panel)
    {
        if (completionFade != null)
        {
            StopCoroutine(completionFade);
            completionFade = null;
        }

        current = panel;
        welcome.SetActive(panel == welcome);
        recipe.SetActive(panel == recipe);
        invalid.SetActive(panel == invalid);
        complete.SetActive(panel == complete);

        if (panel == null)
        {
            ResumeGameplay();
            return;
        }

        if (!IsModalOpen)
        {
            previousTimeScale = Time.timeScale;
            Time.timeScale = 0f;
            locomotionWasActive = xrLocomotion.activeSelf;
            xrLocomotion.SetActive(false);
            IsModalOpen = true;
        }

        if (desktopCamera.isActiveAndEnabled)
            desktopCamera.GetComponentInParent<DesktopPlayer>()?.EnterInteractionMode();
        ConfigureCanvas(xrCamera.isActiveAndEnabled && !desktopCamera.isActiveAndEnabled);
    }

    void ResumeGameplay()
    {
        if (!IsModalOpen)
            return;

        IsModalOpen = false;
        Time.timeScale = previousTimeScale;
        if (xrLocomotion != null)
            xrLocomotion.SetActive(locomotionWasActive);
    }

    void ConfigureCanvas(bool useXR)
    {
        worldSpace = useXR;
        desktopRaycaster.enabled = !useXR;
        xrRaycaster.enabled = useXR;
        canvas.renderMode = useXR ? RenderMode.WorldSpace : RenderMode.ScreenSpaceOverlay;
        canvas.worldCamera = useXR ? xrCamera : null;
        foreach (var graphic in posterGraphics)
            graphic.material = useXR ? xrPosterMaterial : null;

        if (uiInput != null)
        {
            uiInput.enableMouseInput = !useXR;
            uiInput.enableTouchInput = !useXR;
            uiInput.enableXRInput = useXR;
        }

        placeAfterTrackingStarts = false;
        if (!useXR)
        {
            transform.localScale = Vector3.one;
            transform.localRotation = Quaternion.identity;
            return;
        }

        var rect = (RectTransform)transform;
        rect.sizeDelta = new Vector2(1600, 900);
        rect.localScale = Vector3.one * .001f;
        if (current != null)
        {
            PlaceXRPanel();
            placeAfterTrackingStarts = !HeadIsTracked();
        }
    }

    void PlaceXRPanel()
    {
        var view = xrCamera.transform;
        var rotation = Quaternion.LookRotation(view.forward, Vector3.up);
        transform.SetPositionAndRotation(view.position + view.forward * 1.5f, rotation);
    }

    static bool HeadIsTracked()
    {
        var head = InputDevices.GetDeviceAtXRNode(XRNode.Head);
        return head.TryGetFeatureValue(CommonUsages.isTracked, out bool tracked) && tracked;
    }
}
