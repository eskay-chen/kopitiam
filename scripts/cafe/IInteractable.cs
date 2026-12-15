namespace Kopitiam;

/// <summary>Something the owner can use by facing its cell and pressing Interact.</summary>
public interface IInteractable
{
	void Interact(CafeOwner owner);
}
