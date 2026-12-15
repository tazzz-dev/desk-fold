namespace DeskFold.Core;

public enum DropOperation
{
    Move,
    Copy
}

public enum DropModifier
{
    None,
    Shift,
    Control
}

public static class DropPlanner
{
    public static DropOperation Plan(string sourcePath, string targetDirectory, DropModifier modifier)
    {
        if (modifier == DropModifier.Shift)
        {
            return DropOperation.Move;
        }

        if (modifier == DropModifier.Control)
        {
            return DropOperation.Copy;
        }

        return SameVolume(sourcePath, targetDirectory) ? DropOperation.Move : DropOperation.Copy;
    }

    public static DropModifier ModifierFrom(bool shift, bool control)
    {
        if (shift)
        {
            return DropModifier.Shift;
        }

        return control ? DropModifier.Control : DropModifier.None;
    }

    public static bool SameVolume(string first, string second)
    {
        var left = VolumeOf(first);
        var right = VolumeOf(second);
        return left is not null && right is not null && string.Equals(left, right, StringComparison.OrdinalIgnoreCase);
    }

    private static string? VolumeOf(string path)
    {
        if (string.IsNullOrWhiteSpace(path))
        {
            return null;
        }

        try
        {
            return Path.GetPathRoot(Path.GetFullPath(path));
        }
        catch (ArgumentException)
        {
            return null;
        }
        catch (NotSupportedException)
        {
            return null;
        }
    }
}
