// Copyright (c) BjjEire. All rights reserved.
// Licensed under the MIT License.

using BjjEire.Application.Common.Exceptions;
using BjjEire.Application.Common.Interfaces;
using BjjEire.Application.Features.Gyms.DTOs;
using BjjEire.Domain.Entities.Gyms;

namespace BjjEire.Application.Features.Gyms.Commands;

public sealed class UpdateGymCommandHandler(IGymService gymService, IRepository<Gym> gymRepository, IMapper mapper)
    : IRequestHandler<UpdateGymCommand, UpdateGymResponse>
{
    public async Task<UpdateGymResponse> Handle(UpdateGymCommand request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        Gym gymEntity = await gymRepository.GetByIdAsync(request.Data.Id, cancellationToken)
            ?? throw new NotFoundException(nameof(Gym), request.Data.Id);

        _ = mapper.Map(request.Data, gymEntity);
        await gymService.UpdateAsync(gymEntity);
        GymDto resultDto = mapper.Map<GymDto>(gymEntity);

        return new UpdateGymResponse { Data = resultDto };
    }
}
