using UnityEngine;
using FMODUnity;
using FMOD.Studio;

public class MusicManager : MonoBehaviour
{
    [SerializeField] private EventReference musicEvent;

    private EventInstance music;

    private void Start()
    {
        music = RuntimeManager.CreateInstance(musicEvent);
        music.start();
    }

    private void OnDestroy()
    {
        music.stop(FMOD.Studio.STOP_MODE.IMMEDIATE);
        music.release();
    }
}
