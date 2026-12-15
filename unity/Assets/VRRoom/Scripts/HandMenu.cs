using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// The hand menu. Turn your left palm towards your face and it appears above your wrist; press its buttons
/// with your right index finger. Without hands: double-tap the headset button (or press M in the Editor)
/// to open it in front of you, and look at a button and tap.
/// </summary>
public class HandMenu : MonoBehaviour
{
    public Transform head;
    public Transform sofaSeat;
    public StereoRenderer stereo;

    internal static readonly Color Normal = new Color(0.16f, 0.13f, 0.12f, 0.88f);
    Transform panel;
    readonly List<MenuButton> buttons = new List<MenuButton>();
    float palmUpTime, palmDownTime;
    bool floating;
    public bool Visible { get; private set; }

    void Start()
    {
        panel = new GameObject("Hand menu").transform;
        panel.SetParent(transform, false);
        var bg = GameObject.CreatePrimitive(PrimitiveType.Quad);
        Destroy(bg.GetComponent<Collider>());
        bg.transform.SetParent(panel, false);
        bg.transform.localPosition = new Vector3(0f, 0f, 0.004f);
        bg.transform.localScale = new Vector3(0.235f, 0.235f, 1f);
        bg.GetComponent<Renderer>().sharedMaterial = RoomMaterials.Transparent(new Color(0.05f, 0.04f, 0.04f, 0.6f));

        var hands = HandTracking.Instance;
        Add(0, 0, Radio.Instance && Radio.Instance.IsOn ? "Radio: on" : "Radio: off", () => { if (!Radio.Instance) return ""; Radio.Instance.Toggle(); return Radio.Instance.IsOn ? "Radio: on" : "Radio: off"; });
        Add(1, 0, "Next song", () => { if (!Radio.Instance) return ""; Radio.Instance.Next(); return "Next song"; });
        Add(2, 0, "Rain: off", () => { if (!Weather.Instance) return ""; Weather.Instance.ToggleRain(); return Weather.Instance.Raining ? "Rain: on" : "Rain: off"; });
        Add(0, 1, "Time: day", () => { if (!Weather.Instance) return ""; return "Time: " + Weather.Instance.NextTime().ToString().ToLowerInvariant(); });
        Add(1, 1, "Sit on sofa", () => { if (PlaySpace.Instance) PlaySpace.Instance.SitOn(sofaSeat); Hide(); return ""; });
        Add(2, 1, "Centre here", () => { if (PlaySpace.Instance) PlaySpace.Instance.Recenter(); return ""; });
        Add(0, 2, "Grid: near", () => { var p = PlaySpace.Instance; if (!p) return ""; p.BoundaryAlways = !p.BoundaryAlways; return p.BoundaryAlways ? "Grid: always" : "Grid: near"; });
        Add(1, 2, "Real room: off", () => { var p = PlaySpace.Instance; if (!p) return ""; p.CameraViewOn = !p.CameraViewOn; return p.CameraViewOn ? "Real room: on" : "Real room: off"; });
        Add(2, 2, stereo ? StereoRenderer.Presets[stereo.Preset].name : "Lens", () => stereo ? stereo.NextPreset() : "");
        Add(0, 3, hands && hands.SwapHands ? "Hands: swapped" : "Hands: normal", () =>
        {
            if (!hands) return "";
            hands.SwapHands = !hands.SwapHands;
            PlayerPrefs.SetInt("vrroom.swapHands", hands.SwapHands ? 1 : 0);
            return hands.SwapHands ? "Hands: swapped" : "Hands: normal";
        });
        Add(1, 3, "Reset objects", () => { foreach (var g in Grabbable.All) g.ResetHome(); return ""; });
        Add(2, 3, "Close", () => { Hide(); return ""; });

        var title = RoomMaterials.Text(panel, "Menu", new Vector3(0f, 0.105f, 0f), 0.014f, new Color(1f, 0.8f, 0.55f));
        title.fontStyle = FontStyle.Bold;
        SetVisible(false);
    }

    void Add(int col, int row, string text, System.Func<string> action)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = "Button " + text;
        go.transform.SetParent(panel, false);
        go.transform.localPosition = new Vector3((col - 1) * 0.073f, 0.07f - row * 0.05f, 0f);
        go.transform.localScale = new Vector3(0.068f, 0.042f, 0.012f);
        var r = go.GetComponent<Renderer>();
        r.sharedMaterial = RoomMaterials.Transparent(Normal);
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        go.GetComponent<BoxCollider>().isTrigger = true;
        var b = go.AddComponent<MenuButton>();
        b.action = action;
        b.face = r;
        b.menu = this;
        b.label = RoomMaterials.Text(panel, text, go.transform.localPosition + new Vector3(0f, 0f, -0.0075f), 0.0085f, Color.white);
        b.label.transform.localRotation = Quaternion.identity;
        buttons.Add(b);
    }

    void SetVisible(bool v)
    {
        Visible = v;
        panel.gameObject.SetActive(v);
    }

    void Hide() { SetVisible(false); floating = false; }

    void Update()
    {
        var hands = HandTracking.Instance;
        var left = hands ? hands.Left : null;

        // Open in front of you with a double tap (or M in the Editor).
        if (VRInput.DoubleTap || VRInput.KeyDown('m'))
        {
            if (Visible) Hide();
            else
            {
                floating = true;
                SetVisible(true);
                Vector3 fwd = Vector3.ProjectOnPlane(head.forward, Vector3.up).normalized;
                panel.position = head.position + fwd * 0.55f + Vector3.down * 0.15f;
                panel.rotation = Quaternion.LookRotation(panel.position - head.position);
            }
        }

        bool palmToFace = false;
        if (left != null && left.visible)
        {
            Vector3 toHead = (head.position - left.palmCenter).normalized;
            palmToFace = Vector3.Dot(left.palmNormal, toHead) > 0.55f;
        }
        if (palmToFace) { palmUpTime += Time.deltaTime; palmDownTime = 0f; }
        else { palmDownTime += Time.deltaTime; palmUpTime = 0f; }

        if (!floating)
        {
            if (!Visible && palmUpTime > 0.35f) SetVisible(true);
            if (Visible && palmDownTime > 0.5f) SetVisible(false);
            if (Visible && left != null && left.visible)
            {
                // Float just above the thumb side of the left hand, facing you.
                Vector3 anchor = left.palmCenter + left.palmNormal * 0.06f + Vector3.up * 0.13f;
                panel.position = Vector3.Lerp(panel.position, anchor, Time.deltaTime * 14f);
                panel.rotation = Quaternion.Slerp(panel.rotation, Quaternion.LookRotation(panel.position - head.position), Time.deltaTime * 10f);
            }
        }

        // Editor shortcuts.
        if (VRInput.KeyDown('r') && Weather.Instance) Weather.Instance.ToggleRain();
        if (VRInput.KeyDown('n') && Weather.Instance) Weather.Instance.NextTime();
        if (VRInput.KeyDown('p') && Radio.Instance) Radio.Instance.Toggle();
    }
}
