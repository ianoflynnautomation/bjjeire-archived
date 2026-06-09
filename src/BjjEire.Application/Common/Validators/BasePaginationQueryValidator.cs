// Copyright (c) BjjEire. All rights reserved.
// Licensed under the MIT License.

using BjjEire.Application.Common.Extensions;

namespace BjjEire.Application.Common.Validators;

public abstract class BasePaginationQueryValidator<T> : AbstractValidator<T>
    where T : BasePaginationQuery
{
    protected BasePaginationQueryValidator()
    {
        _ = RuleFor(x => x.Page)
            .GreaterThan(0)
            .WithName(nameof(BasePaginationQuery.Page))
            .WithMessage(ValidationMessages.GreaterThan.Message("0"))
            .WithErrorCode(ValidationMessages.GreaterThan.ErrorCode);

        _ = RuleFor(x => x.PageSize)
            .ApplyInclusiveBetweenValidator(
                nameof(BasePaginationQuery.PageSize),
                BasePaginationQuery.MinPageSize,
                BasePaginationQuery.MaxPageSize);
    }
}
