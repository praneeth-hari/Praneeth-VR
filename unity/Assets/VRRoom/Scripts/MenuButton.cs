using UnityEngine;

/// <summary>One button of the hand menu: press it with a fingertip, or look at it and tap.</summary>
public class MenuButton : MonoBehaviour, IPokeable, IGazeTarget
{
    public System.Func<string> action;
    public TextMesh label;
    public Renderer face;
    public HandMenu menu;
    float last;
    public void OnPoke(Vector3 p) => Press();
    public void OnGazeEnter() { face.material.color = new Color(0.98f, 0.62f, 0.3f, 0.95f); }
    public void OnGazeExit() { face.material.color = HandMenu.Normal; }
    public void OnGazeClick() => Press();
    void Press()
    {
        if (Time.time - last < 0.5f || !menu.Visible) return;
        last = Time.time;
        string result = action();
        if (!string.IsNullOrEmpty(result)) label.text = result;
        face.material.color = new Color(1f, 0.85f, 0.5f, 1f);
        Invoke(nameof(Restore), 0.15f);
        ProceduralAudio.PlayAt(ProceduralAudio.Click(), transform.position, 0.5f, 1.5f);
    }
    void Restore() => face.material.color = HandMenu.Normal;
}
