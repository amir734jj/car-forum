using Data;
using Logic.DependencyInjection;
using Logic.Interfaces;
using Models.Entities;
using Shared;
using SqlQueryBuilderAot.Enums;

namespace Logic.Services;

internal sealed class TopCarsService(
    DatabaseContext database) : ITopCarsService, IApplicationScoped
{
    public async Task<IReadOnlyList<TopGarageCarResponse>> GetAsync(
        CancellationToken cancellationToken)
    {
        var query = database.Build(builder => builder.CreateSelect<TopGarageCarRow>()
            .FromSubquery<GarageCarRow>(cars => cars
                .Select(car => car.Make, car => car.Model, car => car.Year)
                .Select(AggregateFunction.Min, car => car.PhotoUrl, "photo_url")
                .Select(AggregateFunction.CountDistinct, car => car.UserId, "owner_count")
                .GroupBy(car => car.Make, car => car.Model, car => car.Year))
            .JoinSubquery<PostRow, TopDiscussionRow>(
                JoinType.Left,
                posts => posts
                    .Select(post => post.Make, post => post.Model, post => post.Year)
                    .Select(AggregateFunction.Count, "discussion_count")
                    .GroupBy(post => post.Make, post => post.Model, post => post.Year),
                (car, discussion) =>
                    car.Make == discussion.Make
                    && car.Model == discussion.Model
                    && car.Year == discussion.Year)
            .Select(
                car => car.Make,
                car => car.Model,
                car => car.Year,
                car => car.PhotoUrl,
                car => car.OwnerCount)
            .Select<TopDiscussionRow>(discussion => discussion.DiscussionCount)
            .OrderByDescending(car => car.OwnerCount)
            .OrderBy(car => car.Make)
            .OrderBy(car => car.Model)
            .OrderByDescending(car => car.Year)
            .Limit(50));

        var cars = (await database.ExecuteAsync(
            query,
            command => command.Connection.QueryAsync<TopGarageCarRow>(
                command.Sql, command.Parameters, command.Transaction),
            cancellationToken,
            name: "TopCarsService.GetAsync")).ToArray();

        return cars
            .Select(car => new TopGarageCarResponse(
                car.Make,
                car.Model,
                car.Year,
                car.PhotoUrl
                    ?? $"/api/car-photos?make={Uri.EscapeDataString(car.Make)}" +
                       $"&model={Uri.EscapeDataString(car.Model)}&year={car.Year}",
                car.OwnerCount,
                car.DiscussionCount ?? 0))
            .ToArray();
    }
}
