using Models;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.AspNetCore.Identity;
using ServiceScan.SourceGenerator;
using Logic.Services;
using Logic.Interfaces;
using Data;
using Logic.Interfaces;
using Models.Entities;

namespace Logic.DependencyInjection;

public static partial class ServiceCollectionExtensions
{
    [GenerateServiceRegistrations(
        AssignableTo = typeof(IApplicationSingleton),
        AsImplementedInterfaces = true,
        Lifetime = ServiceLifetime.Singleton)]
    private static partial IServiceCollection AddApplicationSingletons(
        this IServiceCollection services);

    [GenerateServiceRegistrations(
        AssignableTo = typeof(IApplicationScoped),
        AsImplementedInterfaces = true,
        Lifetime = ServiceLifetime.Scoped)]
    private static partial IServiceCollection AddApplicationScopedServices(
        this IServiceCollection services);

    [GenerateServiceRegistrations(
        AssignableTo = typeof(IUserStore<ApplicationUser>),
        AsImplementedInterfaces = true,
        Lifetime = ServiceLifetime.Scoped)]
    private static partial IServiceCollection AddIdentityStore(
        this IServiceCollection services);

    [GenerateServiceRegistrations(
        AssignableTo = typeof(IRoleStore<ApplicationRole>),
        AsImplementedInterfaces = true,
        Lifetime = ServiceLifetime.Scoped)]
    private static partial IServiceCollection AddIdentityRoleStore(
        this IServiceCollection services);

    [GenerateServiceRegistrations(
        AssignableTo = typeof(IForumService),
        AsImplementedInterfaces = true,
        Lifetime = ServiceLifetime.Scoped)]
    private static partial IServiceCollection AddForumService(
        this IServiceCollection services);

    [GenerateServiceRegistrations(
        AssignableTo = typeof(IJwtTokenService),
        AsImplementedInterfaces = true,
        Lifetime = ServiceLifetime.Scoped)]
    private static partial IServiceCollection AddJwtTokenService(
        this IServiceCollection services);

    [GenerateServiceRegistrations(
        AssignableTo = typeof(IApplicationTransient),
        AsSelf = true,
        Lifetime = ServiceLifetime.Transient)]
    private static partial IServiceCollection AddApplicationTransientServices(
        this IServiceCollection services);

    public static IServiceCollection AddApplicationServices(this IServiceCollection services) =>
        services
            .AddSingleton<IDbConnectionFactory, DbConnectionFactory>()
            .AddSingleton<DatabaseContext>()
            .AddSingleton<IImageObjectStorage, SpacesImageObjectStorage>()
            .AddApplicationSingletons()
            .AddApplicationScopedServices()
            .AddIdentityStore()
            .AddIdentityRoleStore()
            .AddForumService()
            .AddJwtTokenService()
            .AddApplicationTransientServices();
}
