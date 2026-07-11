// Copyright (c) BjjEire. All rights reserved.
// Licensed under the MIT License.

using BjjEire.Application.Common.Validators;
using BjjEire.Application.Features.BjjEvents.Queries;

namespace BjjEire.Application.Features.BjjEvents.Validators;

public class GetBjjEventPaginationQueryValidator : BasePaginationQueryValidator<GetBjjEventPaginationQuery>
{
    public GetBjjEventPaginationQueryValidator()
    {
        _ = RuleFor(x => x.County)
            .IsInEnum()
            .When(x => x.County.HasValue)
            .WithMessage("The provided County is not valid.");

        _ = RuleForEach(x => x.Types)
           .IsInEnum()
           .When(x => x.Types is not null)
           .WithMessage("The provided Type is not valid.");
    }
}
