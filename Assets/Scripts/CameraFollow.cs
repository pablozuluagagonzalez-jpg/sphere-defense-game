using UnityEngine;

/// <summary>
/// Over-the-shoulder camera centred on the player sphere. It orbits behind the player
/// using the player's turn (yaw) and look (pitch) angles, so it always faces where you aim.
/// </summary>
public class CameraFollow : MonoBehaviour
{
    PlayerController player;
    float distance;
    float lookHeight;

    /// <param name="distance">How far behind the sphere the camera sits.</param>
    /// <param name="lookHeight">Aim point above the sphere's centre. 0 = sphere dead centre on screen;
    /// a little higher shows more of the stage ahead.</param>
    public void Init(PlayerController player, float distance, float lookHeight)
    {
        this.player = player;
        this.distance = distance;
        this.lookHeight = lookHeight;
        LateUpdate(); // start in place
    }

    void LateUpdate()
    {
        if (player == null) return;
        Vector3 pivot = player.transform.position + Vector3.up * lookHeight;
        // Recoil kicks the view up (smaller pitch) and jitters it sideways.
        Quaternion rot = Quaternion.Euler(player.Pitch - player.RecoilPitch, player.Yaw + player.RecoilYaw, 0f);
        transform.position = pivot - rot * Vector3.forward * distance;
        transform.rotation = rot;
    }
}
