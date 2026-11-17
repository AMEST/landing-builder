using LandingBuilder.Core.Models;
using LandingBuilder.Core.Services;

namespace LandingBuilder.Tests.Core;

public class BlockTreeValidatorTests
{
    private static BlockNode Node(string id = "n", string type = "section", List<BlockNode>? children = null) =>
        new() { Id = id, Type = type, Children = children };

    [Fact]
    public void ShouldReturnValid_WhenTreeIsValid()
    {
        var root = Node("root", "section", new List<BlockNode> { Node("a"), Node("b", "text") });

        var (valid, code) = BlockTreeValidator.Validate(root);

        valid.Should().BeTrue();
        code.Should().BeNull();
    }

    [Fact]
    public void ShouldReturnValid_WhenRootHasNoChildren()
    {
        var (valid, _) = BlockTreeValidator.Validate(Node("root"));

        valid.Should().BeTrue();
    }

    [Fact]
    public void ShouldReturnInvalid_WhenBlockIdIsEmpty()
    {
        var (valid, code) = BlockTreeValidator.Validate(Node(id: ""));

        valid.Should().BeFalse();
        code.Should().Be(BlockTreeValidator.InvalidStructure);
    }

    [Fact]
    public void ShouldReturnInvalid_WhenBlockTypeIsNull()
    {
        var root = Node();
        root.Type = null!;

        var (valid, _) = BlockTreeValidator.Validate(root);

        valid.Should().BeFalse();
    }

    [Fact]
    public void ShouldReturnInvalid_WhenIdsAreDuplicated()
    {
        var root = Node("root", "section", new List<BlockNode> { Node("dup"), Node("dup") });

        var (valid, code) = BlockTreeValidator.Validate(root);

        valid.Should().BeFalse();
        code.Should().Be(BlockTreeValidator.InvalidStructure);
    }

    [Fact]
    public void ShouldReturnInvalid_WhenDepthExceedsMax()
    {
        var root = Node("root");
        var current = root;
        for (var i = 0; i < BlockTreeValidator.MaxDepth + 2; i++)
        {
            var child = Node($"child-{i}");
            current.Children = new List<BlockNode> { child };
            current = child;
        }

        var (valid, _) = BlockTreeValidator.Validate(root);

        valid.Should().BeFalse();
    }

    [Fact]
    public void ShouldReturnValid_WhenDepthEqualsMax()
    {
        var root = Node("root");
        var current = root;
        for (var i = 0; i < BlockTreeValidator.MaxDepth; i++)
        {
            var child = Node($"child-{i}");
            current.Children = new List<BlockNode> { child };
            current = child;
        }

        var (valid, _) = BlockTreeValidator.Validate(root);

        valid.Should().BeTrue();
    }

    [Fact]
    public void ShouldReturnInvalid_WhenBlockCountExceedsMax()
    {
        var children = Enumerable.Range(0, BlockTreeValidator.MaxBlocks)
            .Select(i => Node($"b{i}"))
            .ToList();
        var root = Node("root", "section", children);

        var (valid, code) = BlockTreeValidator.Validate(root);

        valid.Should().BeFalse();
        code.Should().Be(BlockTreeValidator.TooManyBlocks);
    }
}
