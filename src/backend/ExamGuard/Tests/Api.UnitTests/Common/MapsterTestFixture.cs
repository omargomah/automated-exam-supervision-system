using API.Mappings;
using Application.Mappings;
using Mapster;
using MapsterMapper;
using Microsoft.Extensions.DependencyInjection;

namespace Api.UnitTests.Common;

public sealed class MapsterTestFixture
{
    private static readonly object InitLock = new();
    private static bool _initialized;

    public TypeAdapterConfig Config { get; }
    public IMapper Mapper { get; }

    public MapsterTestFixture()
    {
        EnsureGlobalSettingsConfigured();
        Config = TypeAdapterConfig.GlobalSettings;
        Mapper = new Mapper(Config);
    }

    public static void EnsureGlobalSettingsConfigured()
    {
        if (_initialized)
        {
            return;
        }

        lock (InitLock)
        {
            if (_initialized)
            {
                return;
            }

            var services = new ServiceCollection();
            services.AddApplicationMappings();
            services.AddApiMappings();
            TypeAdapterConfig.GlobalSettings.Compile();
            _initialized = true;
        }
    }
}

[CollectionDefinition(Name)]
public sealed class MapsterCollection : ICollectionFixture<MapsterTestFixture>
{
    public const string Name = "Mapster";
}
