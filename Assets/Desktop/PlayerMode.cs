using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.XR.Interaction.Toolkit.Inputs.Simulation;

[DefaultExecutionOrder(-100)]
public sealed class PlayerMode : MonoBehaviour
{
    [SerializeField] GameObject desktopPlayer;
    [SerializeField] GameObject xrOrigin;

    XRInteractionSimulator[] simulators = Array.Empty<XRInteractionSimulator>();
    bool vrActive;

    void Awake()
    {
        bool useVR = !Application.isEditor && (Application.platform == RuntimePlatform.Android ||
            Array.Exists(Environment.GetCommandLineArgs(), argument => argument == "-vr"));
        SetVR(useVR);
    }

    void Start()
    {
        // XRI creates its simulator after scene load, before the first Update.
        simulators = FindObjectsByType<XRInteractionSimulator>(FindObjectsInactive.Include);
        SetVR(vrActive);
    }

    void Update()
    {
        if (!Application.isEditor || Keyboard.current == null)
            return;

        if (Keyboard.current.f1Key.wasPressedThisFrame)
            SetVR(false);
        else if (Keyboard.current.f2Key.wasPressedThisFrame)
            SetVR(true);
    }

    public void SetVR(bool useVR)
    {
        vrActive = useVR;
        if (useVR)
        {
            desktopPlayer.SetActive(false);
            xrOrigin.SetActive(true);
        }
        else
        {
            xrOrigin.SetActive(false);
            desktopPlayer.SetActive(true);
        }

        foreach (var simulator in simulators)
            if (simulator != null)
                simulator.gameObject.SetActive(useVR);
    }
}
