// Copyright (c) BjjEire. All rights reserved.
// Licensed under the MIT License.

namespace BjjEire.Seeder.UnitTests;

public sealed class SeederArgsParserTests
{
    [Fact]
    public void Parse_NoArgs_ReturnsAllDefaultsFalse()
    {
        (SeederArgs? args, string? error) = SeederArgsParser.Parse([]);

        error.ShouldBeNull();
        args.ShouldNotBeNull();
        args.Validate.ShouldBeFalse();
        args.DryRun.ShouldBeFalse();
        args.Force.ShouldBeFalse();
        args.Prune.ShouldBeFalse();
        args.Help.ShouldBeFalse();
        args.Collection.ShouldBeNull();
    }

    [Fact]
    public void Parse_AllKnownFlags_AreRecognised()
    {
        (SeederArgs? args, string? error) = SeederArgsParser.Parse(
            ["--validate", "--dry-run", "--force", "--prune", "--collection", "Gym"]);

        error.ShouldBeNull();
        args.ShouldNotBeNull();
        args.Validate.ShouldBeTrue();
        args.DryRun.ShouldBeTrue();
        args.Force.ShouldBeTrue();
        args.Prune.ShouldBeTrue();
        args.Collection.ShouldBe("Gym");
    }

    [Theory]
    [InlineData("--help")]
    [InlineData("-h")]
    public void Parse_Help_SetsHelpFlag(string flag)
    {
        (SeederArgs? args, string? error) = SeederArgsParser.Parse([flag]);

        error.ShouldBeNull();
        args.ShouldNotBeNull();
        args.Help.ShouldBeTrue();
    }

    [Theory]
    [InlineData("--dryrun")]
    [InlineData("--force-run")]
    [InlineData("-dry-run")]
    [InlineData("gym")]
    public void Parse_UnknownArgument_ReturnsError(string arg)
    {
        (SeederArgs? args, string? error) = SeederArgsParser.Parse([arg]);

        args.ShouldBeNull();
        error.ShouldNotBeNull();
        error.ShouldContain(arg);
    }

    [Fact]
    public void Parse_CollectionWithoutValue_ReturnsError()
    {
        (SeederArgs? args, string? error) = SeederArgsParser.Parse(["--collection"]);

        args.ShouldBeNull();
        error.ShouldNotBeNull();
        error.ShouldContain("--collection");
    }

    [Fact]
    public void Parse_CollectionFollowedByFlag_ReturnsError()
    {
        (SeederArgs? args, string? error) = SeederArgsParser.Parse(["--collection", "--dry-run"]);

        args.ShouldBeNull();
        error.ShouldNotBeNull();
    }
}
