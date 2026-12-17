using UnityEngine;

/// <summary>
/// Put this on an empty GameObject in the scene (the editor menu does it for you).
/// The game also auto-starts in any scene, so this is just for clarity.
/// </summary>
public class GameBootstrap : MonoBehaviour
{
    void Awake()
    {
        if (GameManager.I == null)
            new GameObject("GameManager").AddComponent<GameManager>();
    }
}
