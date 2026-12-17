using UnityEngine;

namespace EarthquakeSurvival
{
    /// <summary>
    /// Base class for all interactive world objects activated with the [E] key.
    /// </summary>
    public abstract class Interactable : MonoBehaviour
    {
        [Header("Interaction")]
        public string promptMessage = "Interact";

        public virtual bool CanInteract(GameObject interactor)
        {
            return gameObject.activeInHierarchy;
        }

        public virtual string GetPromptText()
        {
            return $"[E] {promptMessage}";
        }

        public abstract void Interact(GameObject interactor);
    }
}
