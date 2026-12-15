using UnityEngine;

public class DoorUnlock : MonoBehaviour
{

    Animator doorAnimator;
    [HideInInspector] public AudioClip openDoor;
    [Range (0 , 1)]
    public float volume;
    
    private bool unlocked;

    void Awake()
    {
        doorAnimator = GetComponent<Animator>();
    }

    void OnTriggerEnter(Collider other)
    {
        if (unlocked)
        {
            return;
        }

        PlayerCC player = other.GetComponent<PlayerCC>();

        if (player == null)
        {
            return;
        }

        if (player.hasDoorPickup)
        {
            unlocked = true;

            doorAnimator.SetBool("HasKey" , true);
            SVAudio.Play(SVCue.Door, transform, volume);
            
        }
    }
}