using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.Networking;

/// <summary>
/// A little radio. Press its buttons with your finger, look at it and tap, or use the hand menu.
/// It plays three songs made in code, plus your own music: copy MP3 files to the phone folder
/// Android/data/com.praneeth.cozyvrroom/files/Music (connect the phone to your PC with USB).
/// </summary>
public class Radio : MonoBehaviour, IGazeTarget
{
    public static Radio Instance { get; private set; }
    public TextMesh display;
    public Renderer dialLight;

    AudioSource src;
    readonly List<string> names = new List<string>();
    readonly List<AudioClip> clips = new List<AudioClip>();
    int index;
    public bool IsOn { get; private set; }

    void Awake() { Instance = this; }

    void Start()
    {
        src = ProceduralAudio.Source(gameObject, true, 0.7f, true);
        src.maxDistance = 14f;
        src.minDistance = 1f;
        for (int i = 0; i < ProceduralAudio.SongNames.Length; i++) { names.Add(ProceduralAudio.SongNames[i]); clips.Add(null); }
        StartCoroutine(LoadUserMusic());
        Show();
    }

    IEnumerator LoadUserMusic()
    {
        string dir = Path.Combine(Application.persistentDataPath, "Music");
        try { Directory.CreateDirectory(dir); } catch (System.Exception) { yield break; }
        string[] files;
        try { files = Directory.GetFiles(dir); } catch (System.Exception) { yield break; }
        foreach (var f in files)
        {
            string ext = Path.GetExtension(f).ToLowerInvariant();
            AudioType type = ext == ".mp3" ? AudioType.MPEG : ext == ".ogg" ? AudioType.OGGVORBIS : ext == ".wav" ? AudioType.WAV : AudioType.UNKNOWN;
            if (type == AudioType.UNKNOWN) continue;
            using (var req = UnityWebRequestMultimedia.GetAudioClip("file://" + f, type))
            {
                ((DownloadHandlerAudioClip)req.downloadHandler).streamAudio = true;
                yield return req.SendWebRequest();
                if (req.result != UnityWebRequest.Result.Success) continue;
                var clip = DownloadHandlerAudioClip.GetContent(req);
                if (!clip) continue;
                clip.name = Path.GetFileNameWithoutExtension(f);
                names.Add(clip.name);
                clips.Add(clip);
            }
        }
    }

    AudioClip Clip(int i)
    {
        if (clips[i] == null) clips[i] = ProceduralAudio.Song(i);
        return clips[i];
    }

    public void Toggle()
    {
        IsOn = !IsOn;
        if (IsOn) { src.clip = Clip(index); src.Play(); }
        else src.Stop();
        Click();
        Show();
    }

    public void Next()
    {
        index = (index + 1) % names.Count;
        if (IsOn) { src.clip = Clip(index); src.Play(); }
        Click();
        Show();
    }

    public void Volume(float delta)
    {
        src.volume = Mathf.Clamp(src.volume + delta, 0.1f, 1f);
        Click();
    }

    public string NowPlaying => IsOn ? names[index] : "Radio off";
    /// <summary>How loud the music is right now (the cat and the room use it).</summary>
    public float Level => IsOn ? src.volume : 0f;

    void Click() => ProceduralAudio.PlayAt(ProceduralAudio.Click(), transform.position, 0.4f, 1.3f);

    void Show()
    {
        if (display) display.text = IsOn ? names[index] : "OFF";
        if (dialLight) dialLight.material.SetColor("_EmissionColor", IsOn ? new Color(1f, 0.6f, 0.2f) : Color.black);
    }

    public void OnGazeEnter() { }
    public void OnGazeExit() { }
    public void OnGazeClick() => Toggle();
}
