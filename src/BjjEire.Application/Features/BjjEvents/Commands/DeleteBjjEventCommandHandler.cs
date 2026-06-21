// Copyright (c) BjjEire. All rights reserved.
// Licensed under the MIT License.

using BjjEire.Application.Common.Exceptions;
using BjjEire.Application.Common.Interfaces;
using BjjEire.Domain.Entities.BjjEvents;

namespace BjjEire.Application.Features.BjjEvents.Commands;

public sealed class DeleteBjjEventCommandHandler(IBjjEventService bjjEventService, IRepository<BjjEvent> bjjEventRepository)
    : IRequestHandler<DeleteBjjEventCommand, DeleteBjjEventResponse>
{
    public async Task<DeleteBjjEventResponse> Handle(DeleteBjjEventCommand request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        BjjEvent bjjEventEntity = await bjjEventRepository.GetByIdAsync(request.Id, cancellationToken)
            ?? throw new NotFoundException("BjjEvent", request.Id);

        await bjjEventService.DeleteAsync(bjjEventEntity);
        return new DeleteBjjEventResponse { IsSuccess = true };
    }
}
