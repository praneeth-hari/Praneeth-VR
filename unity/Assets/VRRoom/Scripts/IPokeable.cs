using UnityEngine;

/// <summary>Anything you can press with your real fingertip (light switch, lamp, radio buttons, menu buttons, door…).</summary>
public interface IPokeable
{
    void OnPoke(Vector3 point);
}

/// <summary>Anything that reacts when your hand strokes it (the cat).</summary>
public interface IPettable
{
    void OnPet(Vector3 handPos, float speed);
}

/// <summary>Anything you pinch and drag instead of picking up (the window sash).</summary>
public interface IDraggable
{
    void BeginDrag(Vector3 point);
    void Drag(Vector3 point);
    void EndDrag();
}
