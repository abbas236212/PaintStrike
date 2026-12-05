using UnityEngine;

/// <summary>
/// The green flag zone in Mission mode. When the player walks into the trigger, the level is won.
/// In Level 5 it stays red (locked) until the Boss is defeated.
/// </summary>
[RequireComponent(typeof(Collider))]
public class Destination : MonoBehaviour
{
    [HideInInspector] public MissionDirector director;
    public Renderer[] glowRenderers;
    public Color openColor = new Color(0.2f, 1f, 0.35f);
    public Color lockedColor = new Color(1f, 0.25f, 0.2f);
    public bool Locked { get; private set; }

    void Start() { SetLocked(Locked); }

    public void SetLocked(bool locked)
    {
        Locked = locked;
        var block = new MaterialPropertyBlock();
        Color c = locked ? lockedColor : openColor;
        block.SetColor("_BaseColor", new Color(c.r, c.g, c.b, 0.45f));
        block.SetColor("_EmissionColor", c * 2f);
        foreach (var r in glowRenderers) if (r != null) r.SetPropertyBlock(block);
    }

    void OnTriggerEnter(Collider other)
    {
        if (Locked || director == null) return;
        if (other.GetComponentInParent<PlayerController>() != null) director.ReachedDestination();
    }
}
