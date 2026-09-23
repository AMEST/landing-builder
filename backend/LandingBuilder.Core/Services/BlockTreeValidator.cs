using LandingBuilder.Core.Models;

namespace LandingBuilder.Core.Services;

public static class BlockTreeValidator
{
    public const int MaxDepth = 5;
    public const int MaxBlocks = 200;

    public static (bool Valid, string Error) Validate(BlockNode root)
    {
        var count = 0;
        var depthOk = true;
        var idSeen = new HashSet<string>();

        void Walk(BlockNode node, int depth)
        {
            count++;
            if (count > MaxBlocks) return;
            if (string.IsNullOrEmpty(node.Id) || node.Type is null) { depthOk = false; return; }
            if (!idSeen.Add(node.Id)) { depthOk = false; return; }
            if (depth > MaxDepth) { depthOk = false; return; }
            if (node.Children is not null)
            {
                foreach (var child in node.Children)
                    Walk(child, depth + 1);
            }
        }

        Walk(root, 0);

        if (count > MaxBlocks) return (false, $"Слишком много блоков (макс. {MaxBlocks})");
        if (!depthOk) return (false, $"Нарушена структура дерева (глубина > {MaxDepth} или дубликаты id)");
        return (true, string.Empty);
    }
}