// Copyright (c) BjjEire. All rights reserved.
// Licensed under the MIT License.

using BjjEire.Application.Common.Interfaces;
using BjjEire.Application.Features.Gyms.Caching;
using BjjEire.Application.Features.Gyms.Services;
using BjjEire.Domain.Entities.Gyms;

using Microsoft.Extensions.Caching.Hybrid;
using Microsoft.Extensions.Logging.Abstractions;

using Moq;

using Shouldly;

namespace BjjEire.Application.UnitTests.Features.Gyms.Services;

// Verifies the write-through cache pattern: on Insert/Update the service must
// evict the tag (kills list pages + stale by-id) BEFORE priming the by-id key
// with the fresh entity. The reverse order would clobber the freshly-set value
// because Set tags the entry and RemoveByTag evicts everything carrying that tag.
[Trait("Feature", "Gyms")]
[Trait("Category", "Unit")]
public sealed class GymServiceWriteThroughTests
{
    private readonly Mock<IRepository<Gym>> _repositoryMock = new();
    private readonly Mock<HybridCache> _cacheMock = new();
    private readonly GymService _sut;

    private readonly List<string> _cacheCallOrder = [];

    public GymServiceWriteThroughTests()
    {
        _ = _cacheMock
            .Setup(c => c.RemoveByTagAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .Callback(() => _cacheCallOrder.Add("RemoveByTag"))
            .Returns(ValueTask.CompletedTask);

        _ = _cacheMock
            .Setup(c => c.SetAsync(
                It.IsAny<string>(),
                It.IsAny<Gym>(),
                It.IsAny<HybridCacheEntryOptions>(),
                It.IsAny<IEnumerable<string>>(),
                It.IsAny<CancellationToken>()))
            .Callback(() => _cacheCallOrder.Add("Set"))
            .Returns(ValueTask.CompletedTask);

        _ = _cacheMock
            .Setup(c => c.RemoveAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .Callback(() => _cacheCallOrder.Add("Remove"))
            .Returns(ValueTask.CompletedTask);

        _sut = new GymService(_repositoryMock.Object, _cacheMock.Object, NullLogger<GymService>.Instance);
    }

    [Fact]
    public async Task UpdateAsync_InvalidatesTagBeforePrimingById()
    {
        Gym entity = new() { Id = "111111111111111111111111", Name = "Test" };
        _ = _repositoryMock
            .Setup(r => r.UpdateAsync(entity, It.IsAny<CancellationToken>()))
            .ReturnsAsync(entity);

        await _sut.UpdateAsync(entity);

        _cacheCallOrder.ShouldBe(["RemoveByTag", "Set"]);
    }

    [Fact]
    public async Task InsertAsync_InvalidatesTagBeforePrimingById()
    {
        Gym entity = new() { Id = "111111111111111111111111", Name = "Test" };
        _ = _repositoryMock
            .Setup(r => r.InsertAsync(entity, It.IsAny<CancellationToken>()))
            .ReturnsAsync(entity);

        await _sut.InsertAsync(entity);

        _cacheCallOrder.ShouldBe(["RemoveByTag", "Set"]);
    }

    [Fact]
    public async Task UpdateAsync_PrimesByIdWithFreshEntity()
    {
        Gym entity = new() { Id = "111111111111111111111111", Name = "Fresh" };
        _ = _repositoryMock
            .Setup(r => r.UpdateAsync(entity, It.IsAny<CancellationToken>()))
            .ReturnsAsync(entity);

        await _sut.UpdateAsync(entity);

        string expectedKey = GymCacheKeys.ById(entity.Id);
        _cacheMock.Verify(c => c.SetAsync(
            expectedKey,
            entity,
            It.IsAny<HybridCacheEntryOptions>(),
            It.Is<IEnumerable<string>>(t => t.Contains(GymCacheKeys.Tag)),
            It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task DeleteAsync_RemovesByIdAndByTag_DoesNotPrime()
    {
        Gym entity = new() { Id = "111111111111111111111111" };
        _ = _repositoryMock
            .Setup(r => r.DeleteAsync(entity, It.IsAny<CancellationToken>()))
            .ReturnsAsync(entity);

        await _sut.DeleteAsync(entity);

        // No Set after Remove — delete must not re-cache the deleted entity.
        _cacheCallOrder.ShouldContain("Remove");
        _cacheCallOrder.ShouldContain("RemoveByTag");
        _cacheCallOrder.ShouldNotContain("Set");
    }
}
