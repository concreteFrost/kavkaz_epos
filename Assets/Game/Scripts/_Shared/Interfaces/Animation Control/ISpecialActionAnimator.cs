public interface ISpecialActionAnimator
{
    bool IsSpecialActionInProgress { get; set; }
    bool TryPlaySpecialAction();
}
