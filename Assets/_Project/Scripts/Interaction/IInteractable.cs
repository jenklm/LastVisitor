namespace LastVisitor
{
    public interface IInteractable
    {
        /// <summary>Text shown next to the crosshair, e.g. "조사하기".</summary>
        string Prompt { get; }
        /// <summary>False hides the prompt (object currently not interactive).</summary>
        bool CanInteract { get; }
        void Interact();
    }
}
