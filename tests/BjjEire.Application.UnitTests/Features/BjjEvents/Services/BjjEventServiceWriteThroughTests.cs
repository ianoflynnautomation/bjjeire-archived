// Copyright (c) BjjEire. All rights reserved.
// Licensed under the MIT License.

using BjjEire.Application.Common.Interfaces;
using BjjEire.Application.Features.BjjEvents.Caching;
using BjjEire.Application.Features.BjjEvents.Services;
using BjjEire.Domain.Entities.BjjEvents;

using Microsoft.Extensions.Caching.Hybrid;
using Microsoft.Extensions.Logging.Abstractions;

using Moq;

using Shouldly;

namespace BjjEire.Application.UnitTests.Features.BjjEvents.Services;

// Mirrors GymServiceWriteThroughTests for BjjEvent.
[Trait("Feature", "BjjEvents")]
[Trait("Category", "Unit")]
public sealed class BjjEventServiceWriteThroughTests
{
    private readonly Mock<IRepository<BjjEvent>> _repositoryMock = new();
    private readonly Mock<HybridCache> _cacheMock = new();
    private readonly BjjEventService _sut;

    private readonly List<string> _cacheCallOrder = [];

    public BjjEventServiceWriteThroughTests()
    {
        _ = _cacheMock
            .Setup(c => c.RemoveByTagAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .Callback(() => _cacheCallOrder.Add("RemoveByTag"))
            .Returns(ValueTask.CompletedTask);

        _ = _cacheMock
            .Setup(c => c.SetAsync(
                It.IsAny<string>(),
                It.IsAny<BjjEvent>(),
                It.IsAny<HybridCacheEntryOptions>(),
                It.IsAny<IEnumerable<string>>(),
                It.IsAny<CancellationToken>()))
            .Callback(() => _cacheCallOrder.Add("Set"))
            .Returns(ValueTask.CompletedTask);

        _ = _cacheMock
            .Setup(c => c.RemoveAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .Callback(() => _cacheCallOrder.Add("Remove"))
            .Returns(ValueTask.CompletedTask);

        _sut = new BjjEventService(_repositoryMock.Object, _cacheMock.Object, NullLogger<BjjEventService>.Instance);
    }

    [Fact]
    public async Task UpdateAsync_InvalidatesTagBeforePrimingById()
    {
        BjjEvent entity = new() { Id = "111111111111111111111111", Name = "Test" };
        _ = _repositoryMock
            .Setup(r => r.UpdateAsync(entity, It.IsAny<CancellationToken>()))
            .ReturnsAsync(entity);

        await _sut.UpdateAsync(entity);

        _cacheCallOrder.ShouldBe(["RemoveByTag", "Set"]);
    }

    [Fact]
    public async Task InsertAsync_InvalidatesTagBeforePrimingById()
    {
        BjjEvent entity = new() { Id = "111111111111111111111111", Name = "Test" };
        _ = _repositoryMock
            .Setup(r => r.InsertAsync(entity, It.IsAny<CancellationToken>()))
            .ReturnsAsync(entity);

        await _sut.InsertAsync(entity);

        _cacheCallOrder.ShouldBe(["RemoveByTag", "Set"]);
    }

    [Fact]
    public async Task UpdateAsync_PrimesByIdWithFreshEntity()
    {
        BjjEvent entity = new() { Id = "111111111111111111111111", Name = "Fresh" };
        _ = _repositoryMock
            .Setup(r => r.UpdateAsync(entity, It.IsAny<CancellationToken>()))
            .ReturnsAsync(entity);

        await _sut.UpdateAsync(entity);

        string expectedKey = BjjEventCacheKeys.ById(entity.Id);
        _cacheMock.Verify(c => c.SetAsync(
            expectedKey,
            entity,
            It.IsAny<HybridCacheEntryOptions>(),
            It.Is<IEnumerable<string>>(t => t.Contains(BjjEventCacheKeys.Tag)),
            It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task DeleteAsync_RemovesByIdAndByTag_DoesNotPrime()
    {
        BjjEvent entity = new() { Id = "111111111111111111111111" };
        _ = _repositoryMock
            .Setup(r => r.DeleteAsync(entity, It.IsAny<CancellationToken>()))
            .ReturnsAsync(entity);

        await _sut.DeleteAsync(entity);

        _cacheCallOrder.ShouldContain("Remove");
        _cacheCallOrder.ShouldContain("RemoveByTag");
        _cacheCallOrder.ShouldNotContain("Set");
    }
}
