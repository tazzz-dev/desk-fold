using DeskFold.Core;
using Xunit;

namespace DeskFold.Core.Tests;

public sealed class RenameGuardTests
{
    private static readonly string[] Siblings = { "laporan.xlsx", "catatan.docx" };

    [Fact]
    public void Validate_AcceptsAFreshName()
    {
        var verdict = RenameGuard.Validate("laporan.xlsx", "laporan final.xlsx", Siblings);

        Assert.True(verdict.Accepted);
    }

    [Fact]
    public void Validate_RejectsEmptyName()
    {
        var verdict = RenameGuard.Validate("laporan.xlsx", "   ", Siblings);

        Assert.Equal(RenameStatus.Empty, verdict.Status);
        Assert.False(verdict.Accepted);
    }

    [Fact]
    public void Validate_RejectsCollisionIgnoringCase()
    {
        var verdict = RenameGuard.Validate("laporan.xlsx", "CATATAN.docx", Siblings);

        Assert.Equal(RenameStatus.Collision, verdict.Status);
        Assert.Contains("catatan.docx", verdict.Message);
    }

    [Fact]
    public void Validate_ReportsUnchangedForTheSameName()
    {
        var verdict = RenameGuard.Validate("laporan.xlsx", "laporan.xlsx", Siblings);

        Assert.Equal(RenameStatus.Unchanged, verdict.Status);
    }

    [Fact]
    public void Validate_AllowsCaseOnlyRename()
    {
        var verdict = RenameGuard.Validate("laporan.xlsx", "Laporan.xlsx", Siblings);

        Assert.True(verdict.Accepted);
    }

    [Fact]
    public void Validate_RejectsSeparatorsAndTrailingDots()
    {
        Assert.Equal(RenameStatus.InvalidCharacters, RenameGuard.Validate("a.txt", "sub/a.txt", Siblings).Status);
        Assert.Equal(RenameStatus.InvalidCharacters, RenameGuard.Validate("a.txt", "a.", Siblings).Status);
    }

    [Fact]
    public void Validate_RejectsReservedDeviceNames()
    {
        Assert.Equal(RenameStatus.Reserved, RenameGuard.Validate("a.txt", "CON.txt", Siblings).Status);
    }
}
