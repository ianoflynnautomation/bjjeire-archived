// Copyright (c) BjjEire. All rights reserved.
// Licensed under the MIT License.

using AutoMapper;

using BjjEire.Application.Common.Exceptions;
using BjjEire.Application.Common.Interfaces;
using BjjEire.Application.Features.BjjEvents.Commands;
using BjjEire.Application.Features.BjjEvents.DTOs;
using BjjEire.Domain.Entities.BjjEvents;

using Moq;

using Shouldly;

namespace BjjEire.Application.UnitTests.Features.BjjEvents.Commands;

[Trait("Feature", "BjjEvents")]
[Trait("Category", "Unit")]
public sealed class UpdateBjjEventCommandHandlerTests
{
    private readonly Mock<IBjjEventService> _serviceMock = new();
    private readonly Mock<IRepository<BjjEvent>> _repositoryMock = new();
    private readonly Mock<IMapper> _mapperMock = new();
    private readonly UpdateBjjEventCommandHandler _handler;

    public UpdateBjjEventCommandHandlerTests()
    {
        _handler = new UpdateBjjEventCommandHandler(_serviceMock.Object, _repositoryMock.Object, _mapperMock.Object);
    }

    [Fact]
    public async Task Handle_EntityFound_MapsUpdateAndReturnsDto()
    {
        // Arrange
        BjjEventDto dto = BjjEventTestData.ValidDto(ObjectIds.Valid1);
        UpdateBjjEventCommand command = new()
        { Data = dto };
        BjjEvent existingEntity = BjjEventTestData.ValidEntity(ObjectIds.Valid1);
        BjjEventDto resultDto = BjjEventTestData.ValidDto(ObjectIds.Valid1);

        _repositoryMock
            .Setup(r => r.GetByIdAsync(ObjectIds.Valid1, It.IsAny<CancellationToken>()))
            .ReturnsAsync(existingEntity);

        _mapperMock
            .Setup(m => m.Map(It.IsAny<BjjEventDto>(), It.IsAny<BjjEvent>()))
            .Returns(existingEntity);

        _serviceMock
            .Setup(s => s.UpdateAsync(existingEntity))
            .Returns(Task.CompletedTask);

        _mapperMock
            .Setup(m => m.Map<BjjEventDto>(It.IsAny<object>()))
            .Returns(resultDto);

        // Act
        UpdateBjjEventResponse response = await _handler.Handle(command, CancellationToken.None);

        // Assert
        response.ShouldNotBeNull();
        response.Data.ShouldBe(resultDto);

        _repositoryMock.Verify(r => r.GetByIdAsync(ObjectIds.Valid1, It.IsAny<CancellationToken>()), Times.Once);
        _serviceMock.Verify(s => s.UpdateAsync(existingEntity), Times.Once);
    }

    [Fact]
    public async Task Handle_EntityNotFound_ThrowsNotFoundException()
    {
        // Arrange
        UpdateBjjEventCommand command = new()
        { Data = BjjEventTestData.ValidDto(ObjectIds.Valid1) };

        _repositoryMock
            .Setup(r => r.GetByIdAsync(ObjectIds.Valid1, It.IsAny<CancellationToken>()))
            .Returns(Task.FromResult<BjjEvent>(null!));

        // Act & Assert
        NotFoundException ex = await Should.ThrowAsync<NotFoundException>(
            () => _handler.Handle(command, CancellationToken.None));

        ex.Message.ShouldContain(ObjectIds.Valid1);
        _serviceMock.Verify(s => s.UpdateAsync(It.IsAny<BjjEvent>()), Times.Never);
    }

    [Fact]
    public async Task Handle_NullRequest_ThrowsArgumentNullException()
    {
        await Should.ThrowAsync<ArgumentNullException>(
            () => _handler.Handle(null!, CancellationToken.None));
    }

    [Fact]
    public async Task Handle_EntityFound_NeverCallsInsertOrDelete()
    {
        BjjEventDto dto = BjjEventTestData.ValidDto(ObjectIds.Valid1);
        UpdateBjjEventCommand command = new()
        { Data = dto };
        BjjEvent entity = BjjEventTestData.ValidEntity(ObjectIds.Valid1);

        _repositoryMock.Setup(r => r.GetByIdAsync(ObjectIds.Valid1, It.IsAny<CancellationToken>())).ReturnsAsync(entity);
        _mapperMock.Setup(m => m.Map(It.IsAny<BjjEventDto>(), It.IsAny<BjjEvent>())).Returns(entity);
        _serviceMock.Setup(s => s.UpdateAsync(It.IsAny<BjjEvent>())).Returns(Task.CompletedTask);
        _mapperMock.Setup(m => m.Map<BjjEventDto>(It.IsAny<object>())).Returns(dto);

        await _handler.Handle(command, CancellationToken.None);

        _serviceMock.Verify(s => s.InsertAsync(It.IsAny<BjjEvent>()), Times.Never);
        _serviceMock.Verify(s => s.DeleteAsync(It.IsAny<BjjEvent>()), Times.Never);
    }
}
