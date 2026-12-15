/// <summary>Anything you can look at and "click" with the gaze dot.</summary>
public interface IGazeTarget
{
    void OnGazeEnter();
    void OnGazeExit();
    void OnGazeClick();
}
