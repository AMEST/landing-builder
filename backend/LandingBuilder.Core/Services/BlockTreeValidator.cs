using LandingBuilder.Core.Models;

namespace LandingBuilder.Core.Services;

/// <summary>
/// Валидатор блочного дерева. Возвращает машиночитаемый код нарушения, а не текст:
/// формулировки живут в Api (локализуются по Accept-Language), Core остаётся без них.
/// </summary>
public static class BlockTreeValidator
{
    public const int MaxDepth = 5;
    public const int MaxBlocks = 200;

    public const string TooManyBlocks = "too_many_blocks";
    public const string InvalidStructure = "invalid_structure";

    public static (bool Valid, string? Code) Validate(BlockNode? root)
    {
        var count = 0;
        var structureOk = true;
        var idSeen = new HashSet<string>();

        void Walk(BlockNode? node, int depth)
        {
            count++;
            if (count > MaxBlocks) return;
            if (node is null || string.IsNullOrWhiteSpace(node.Id) || string.IsNullOrWhiteSpace(node.Type) || node.Props is null) { structureOk = false; return; }
            if (!idSeen.Add(node.Id)) { structureOk = false; return; }
            if (depth > MaxDepth) { structureOk = false; return; }
            if (node.Children is not null)
            {
                foreach (var child in node.Children)
                    Walk(child, depth + 1);
            }
        }

        Walk(root, 0);

        if (count > MaxBlocks) return (false, TooManyBlocks);
        if (!structureOk) return (false, InvalidStructure);
        return (true, null);
    }
}
