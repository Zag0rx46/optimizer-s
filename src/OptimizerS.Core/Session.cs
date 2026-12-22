namespace OptimizerS.Core;

public sealed class Session
{
    public int SelectedCount => 0;
    private Guid current;
    public Guid StartReview() => current = Guid.NewGuid();
    public bool IsCurrent(Guid id) => id != Guid.Empty && id == current;
    public void Stop() => current = Guid.Empty;
}
