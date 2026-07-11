// Copyright (c) BjjEire. All rights reserved.
// Licensed under the MIT License.

using BjjEire.Application.Common.Interfaces;

using Microsoft.Extensions.DependencyInjection;

namespace BjjEire.Application.IntegrationTests.Infrastructure;

// Verifies the IExpiringEntity → MongoRepository hook actually persists the
// computed ExpiresAt onto the document. End-to-end through the real driver
// against a real Testcontainers Mongo.
[Collection(BjjEventApplicationCollection.Name)]
[Trait("Feature", "TTL")]
[Trait("Category", "Integration")]
public sealed class ExpiresAtStampingIntegrationTests : ApplicationTestBase
{
    private readonly CustomApiFactory _apiFactory;

    public ExpiresAtStampingIntegrationTests(CustomApiFactory apiFactory) : base(apiFactory)
    {
        _apiFactory = apiFactory;
    }

    [Fact]
    public async Task CreateBjjEvent_PersistsExpiresAt_EqualToEndDatePlusGrace()
    {
        CreateBjjEventCommand command = BjjEventTestDataFactory.GetValidBjjEventCommand();
        DateTime? endDate = command.Data.Schedule.EndDate;
        endDate.ShouldNotBeNull();

        CreateBjjEventResponse response = await SendAsync(command);

        BjjEvent? entity = await LoadEntityAsync(response.Data.Id!);
        entity.ShouldNotBeNull();
        entity.ExpiresAt.ShouldNotBeNull();
        entity.ExpiresAt.Value.ShouldBe(endDate.Value.Add(BjjEvent.ExpiryGrace));
    }

    [Fact]
    public async Task UpdateBjjEvent_ChangingEndDate_RestampsExpiresAt()
    {
        CreateBjjEventResponse created = await SendAsync(BjjEventTestDataFactory.GetValidBjjEventCommand());

        BjjEvent? before = await LoadEntityAsync(created.Data.Id!);
        before.ShouldNotBeNull();
        DateTime originalExpiry = before.ExpiresAt!.Value;

        BjjEventDto dto = BjjEventTestDataFactory.GetValidBjjEventDto();
        dto.Id = created.Data.Id!;
        DateTime newStart = (before.Schedule.EndDate ?? DateTime.UtcNow.Date).AddDays(1);
        DateTime newEnd = newStart.AddDays(30);
        dto.Schedule = new BjjEventScheduleDto
        {
            Kind = ScheduleKind.FixedDates,
            StartDate = newStart,
            EndDate = newEnd,
            Sessions =
            [
                new BjjEventSessionDto
                {
                    Date = newStart,
                    StartTime = TimeSpan.FromHours(10),
                    EndTime = TimeSpan.FromHours(18)
                }
            ]
        };

        await SendAsync(new UpdateBjjEventCommand { Data = dto });

        BjjEvent? after = await LoadEntityAsync(created.Data.Id!);
        after.ShouldNotBeNull();
        after.ExpiresAt.ShouldNotBeNull();
        // Mongo stores DateTime at millisecond precision; allow 1ms tolerance.
        Math.Abs((after.ExpiresAt.Value - newEnd.Add(BjjEvent.ExpiryGrace)).TotalMilliseconds).ShouldBeLessThanOrEqualTo(1);
        after.ExpiresAt.Value.ShouldNotBe(originalExpiry);
    }

    private async Task<BjjEvent?> LoadEntityAsync(string id)
    {
        using IServiceScope scope = _apiFactory.Services.CreateScope();
        IRepository<BjjEvent> repo = scope.ServiceProvider.GetRequiredService<IRepository<BjjEvent>>();
        return await repo.GetByIdAsync(id);
    }
}
