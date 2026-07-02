// Copyright (c) BjjEire. All rights reserved.
// Licensed under the MIT License.

namespace BjjEire.Seeder.UnitTests;

public sealed class EnvironmentGuardTests
{
    [Theory]
    [InlineData("Development")]
    [InlineData("development")]
    [InlineData("DEVELOPMENT")]
    public void IsAllowed_Development_ReturnsTrue(string environment)
        => EnvironmentGuard.IsAllowed(environment, isForce: false).ShouldBeTrue();

    [Theory]
    [InlineData("Production")]
    [InlineData("Staging")]
    public void IsAllowed_NonDevelopmentWithoutForce_ReturnsFalse(string environment)
        => EnvironmentGuard.IsAllowed(environment, isForce: false).ShouldBeFalse();

    [Theory]
    [InlineData("Production")]
    [InlineData("Staging")]
    public void IsAllowed_NonDevelopmentWithForce_ReturnsTrue(string environment)
        => EnvironmentGuard.IsAllowed(environment, isForce: true).ShouldBeTrue();
}
