using UnityEngine;
using FMODUnity;
public class SFXController1 : MonoBehaviour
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

    public void ShowTrigger2()
    {
        Debug.Log("Sound Triggered");
        RuntimeManager.PlayOneShot(footstepSound, transform.position);
    }
}
