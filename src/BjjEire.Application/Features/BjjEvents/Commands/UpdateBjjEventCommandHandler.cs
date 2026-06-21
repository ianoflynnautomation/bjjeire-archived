// Copyright (c) BjjEire. All rights reserved.
// Licensed under the MIT License.

using BjjEire.Application.Common.Exceptions;
using BjjEire.Application.Common.Interfaces;
using BjjEire.Application.Features.BjjEvents.DTOs;
using BjjEire.Domain.Entities.BjjEvents;

namespace BjjEire.Application.Features.BjjEvents.Commands;

public sealed class UpdateBjjEventCommandHandler(IBjjEventService bjjEventService, IRepository<BjjEvent> bjjEventRepository, IMapper mapper)
    : IRequestHandler<UpdateBjjEventCommand, UpdateBjjEventResponse>
{
    public async Task<UpdateBjjEventResponse> Handle(UpdateBjjEventCommand request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        BjjEvent bjjEventEntity = await bjjEventRepository.GetByIdAsync(request.Data.Id, cancellationToken)
            ?? throw new NotFoundException(nameof(BjjEvent), request.Data.Id);

        _ = mapper.Map(request.Data, bjjEventEntity);
        await bjjEventService.UpdateAsync(bjjEventEntity);
        BjjEventDto resultDto = mapper.Map<BjjEventDto>(bjjEventEntity);

        return new UpdateBjjEventResponse { Data = resultDto };
    }
}
