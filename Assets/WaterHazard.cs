using UnityEngine;

public class WaterHazard : MonoBehaviour
{
    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (!collision.CompareTag("Player"))
        {
            return;
        }

        PlayerRespawn respawn = collision.GetComponent<PlayerRespawn>();
        if (respawn == null)
        {
            Debug.LogError("The Player needs a PlayerRespawn component to respawn from water.", collision);
            return;
        }

        SwingController swing = collision.GetComponent<SwingController>();
        if (swing != null)
        {
            swing.ReleaseSwing();
        }

        respawn.Respawn();
    }
}
