using UnityEngine;

public interface IInteractable
{
    string InteractionName { get; }
    string InteractionAction { get; }
    Vector2 InteractionPosition { get; }
    float InteractionRange { get; }
    bool IsInteractionEligible { get; }
    bool TryInteract();
}
