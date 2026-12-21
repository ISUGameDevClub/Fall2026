using UnityEngine;
using FMODUnity;
public class SFXController : MonoBehaviour
{
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    [SerializeField] private EventReference footstepSound;

    void Start()
    {

    }

    // Update is called once per frame
    void Update()
    {

    }

    public void ShowTrigger()
    {
        Debug.Log("Sound Triggered");
        RuntimeManager.PlayOneShot(footstepSound, transform.position);
    }
}
