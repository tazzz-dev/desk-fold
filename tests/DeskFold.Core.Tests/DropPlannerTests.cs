using DeskFold.Core;
using Xunit;

namespace DeskFold.Core.Tests;

public sealed class DropPlannerTests
{
    [Fact]
    public void Plan_SameVolumeMoves()
    {
        Assert.Equal(DropOperation.Move, DropPlanner.Plan(@"C:\src\a.txt", @"C:\Kerja", DropModifier.None));
    }

    [Fact]
    public void Plan_DifferentVolumeCopies()
    {
        Assert.Equal(DropOperation.Copy, DropPlanner.Plan(@"D:\src\a.txt", @"C:\Kerja", DropModifier.None));
    }

    [Fact]
    public void Plan_ShiftForcesMoveEvenAcrossVolumes()
    {
        Assert.Equal(DropOperation.Move, DropPlanner.Plan(@"D:\src\a.txt", @"C:\Kerja", DropModifier.Shift));
    }

    [Fact]
    public void Plan_ControlForcesCopyEvenOnSameVolume()
    {
        Assert.Equal(DropOperation.Copy, DropPlanner.Plan(@"C:\src\a.txt", @"C:\Kerja", DropModifier.Control));
    }

    [Fact]
    public void SameVolume_ComparesPathRootsIgnoringCase()
    {
        Assert.True(DropPlanner.SameVolume(@"c:\a\b.txt", @"C:\other"));
        Assert.False(DropPlanner.SameVolume(@"C:\a", @"D:\b"));
    }

    [Fact]
    public void ModifierFrom_PrefersShiftAndIgnoresPlainDrag()
    {
        Assert.Equal(DropModifier.Shift, DropPlanner.ModifierFrom(shift: true, control: false));
        Assert.Equal(DropModifier.Control, DropPlanner.ModifierFrom(shift: false, control: true));
        Assert.Equal(DropModifier.None, DropPlanner.ModifierFrom(shift: false, control: false));
    }
}
