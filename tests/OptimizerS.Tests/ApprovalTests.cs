using OptimizerS.Core;

public sealed class ApprovalTests
{
    internal static readonly RootPair Roots = new("vol", "src", "dst");
    internal static readonly FileSnapshot A = new("dosya 1.zip", "vol-1", 200, 1, 2, 3);
    internal static readonly FileSnapshot B = new("dosya 2.zip", "vol-2", 400, 1, 2, 4);

    [Fact]
    public void ExpirationCoversBothDialogAndIssuedBatch()
    {
        var clock = new Clock();
        var policy = new Approval(clock);
        var id = policy.Begin(Roots, [A]);
        clock.Advance();
        Assert.Null(policy.Create(id, [A], true));
        var batch = policy.Create(policy.Begin(Roots, [A]), [A], true)!;
        Assert.True(batch.Current);
        clock.Advance();
        Assert.False(batch.Current);
    }

    private sealed class Clock : TimeProvider
    {
        private long elapsed;
        public override long GetTimestamp() => elapsed;
        public void Advance() => elapsed += TimestampFrequency * 120;
    }

    [Fact]
    public void ExplicitExactNonemptySelectionOnly()
    {
        var policy = new Approval();
        var id = policy.Begin(Roots, [A]);
        Assert.Null(policy.Create(id, [], true));
        Assert.Null(policy.Create(id, [A, A], true));
        Assert.Null(policy.Create(id, [B], true));
        Assert.Null(policy.Create(id, [A with { Size = 10 }], true));
        Assert.Null(policy.Create(id, [A], false));
        Assert.Null(policy.Create(Guid.Empty, [A], true));
        Assert.NotNull(policy.Create(id, [A], true));
        Assert.Null(policy.Create(id, [A], true));
    }

    [Fact]
    public void FreezeListAndInvalidateOnSelectionOrRefresh()
    {
        var policy = new Approval();
        List<FileSnapshot> selection = [A];
        var id = policy.Begin(Roots, [A, B]);
        var batch = policy.Create(id, selection, true)!;
        Assert.NotNull(batch);
        selection.Add(B);
        Assert.Equal(A, Assert.Single(batch.Files));
        var next = policy.Begin(Roots, [A]);
        Assert.False(batch.Current);
        Assert.Null(policy.Create(id, [A], true));
        var approved = policy.Create(next, [A], true)!;
        policy.Invalidate();
        Assert.False(approved.Current);
    }

    [Fact]
    public void RefuseUnsafeMetadataAndAliases()
    {
        foreach (var file in new[] { A with { Name = @"..\a" }, A with { Name = "NUL" },
            A with { Name = "dosya:stream" }, A with { Attributes = FileAttributes.ReparsePoint },
            A with { Links = 2 }, A with { Changed = 0 }, A with { Identity = "" }, A with { Size = -1 } })
        {
            var policy = new Approval();
            Assert.Null(policy.Create(policy.Begin(Roots, [file]), [file], true));
        }
        var other = new Approval();
        Assert.Null(other.Create(other.Begin(Roots, [A, B with { Identity = A.Identity }]), [A], true));
        Assert.Null(other.Create(other.Begin(Roots with { Vault = Roots.Source }, [A]), [A], true));
    }
}
