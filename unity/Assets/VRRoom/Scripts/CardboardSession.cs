using UnityEngine;

/// <summary>Keeps the screen awake and handles the Cardboard buttons: the gear (scan your headset's QR code),
/// the X (quit) and holding the headset button (re-centre the view).</summary>
public class CardboardSession : MonoBehaviour
{
    void Start()
    {
        Screen.sleepTimeout = SleepTimeout.NeverSleep;
        Application.targetFrameRate = 90;
        QualitySettings.vSyncCount = 0;
#if VRROOM_CARDBOARD && UNITY_ANDROID && !UNITY_EDITOR
        if (!Google.XR.Cardboard.Api.HasDeviceParams()) Google.XR.Cardboard.Api.ScanDeviceParams();
#endif
    }

#if VRROOM_CARDBOARD && UNITY_ANDROID && !UNITY_EDITOR
    void Update()
    {
        if (Google.XR.Cardboard.Api.IsGearButtonPressed) Google.XR.Cardboard.Api.ScanDeviceParams();
        if (Google.XR.Cardboard.Api.IsCloseButtonPressed) Application.Quit();
        if (Google.XR.Cardboard.Api.IsTriggerHeldPressed) Google.XR.Cardboard.Api.Recenter();
        if (Google.XR.Cardboard.Api.HasNewDeviceParams()) Google.XR.Cardboard.Api.ReloadDeviceParams();
        Google.XR.Cardboard.Api.UpdateScreenParams();
    }
#endif
}
