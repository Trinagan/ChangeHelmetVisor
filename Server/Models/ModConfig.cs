using System.Reflection;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.Extensions.DependencyInjection;
using SPTarkov.DI.Annotations;
using SPTarkov.Server.Core.DI;
using SPTarkov.Server.Core.Helpers.Server;
using SPTarkov.Server.Core.Utils.Json.Converters;
using SPTarkov.Server.Web.Models.Configs;
using SPTarkov.Server.Web.Services;

namespace ChangeHelmetVisorServer.Models
{
    public record ModConfig
    {
        [JsonPropertyName("allFaceShields")]
        public bool AllFaceShields { get; set; } = true;
        [JsonPropertyName("maskType")]
        public string MaskType { get; set; } = "Wide";
        [JsonPropertyName("specificFaceShields")]
        public Dictionary<string, string> SpecificFaceShields { get; set; } = new Dictionary<string, string>()
        {
            { "5c0919b50db834001b7ce3b9", "Wide" },
            {"5c0e842486f77443a74d2976", "NoMask" },
            {"5aa7e373e5b5b000137b76f0", "Narrow" }
        };
    }

    public class RegisterConfig : IOnDIConstruct
    {
        public static async Task OnDIConstructAsync(
            IServiceCollection serviceCollection,
            CancellationToken cancellationToken
            )
        {
            var jsonOptions = new JsonSerializerOptions()
            {
                ReadCommentHandling = JsonCommentHandling.Skip,
                AllowTrailingCommas = true,
                Converters = { new StringToMongoIdConverter() }
            };

            ModConfig config = await LoadConfigAsync(jsonOptions, cancellationToken);

            serviceCollection.AddSingleton(config);
        }

        private static async Task<ModConfig> LoadConfigAsync(JsonSerializerOptions jsonOptions, CancellationToken cancellationToken)
        {
            var configPath = Path.Combine(Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location) ?? throw new InvalidOperationException(), "config.json");

            if (!File.Exists(configPath))
            {
                var defaultConfig = new ModConfig();
                await SaveConfigAsync(defaultConfig, configPath, jsonOptions, cancellationToken);
                return defaultConfig;
            }

            await using FileStream stream = File.OpenRead(configPath);
            var config = await JsonSerializer.DeserializeAsync<ModConfig>(stream, jsonOptions);

            return config ?? new ModConfig();
        }

        private static async Task SaveConfigAsync(ModConfig config, string path, JsonSerializerOptions jsonOptions, CancellationToken cancellationToken)
        {
            await using FileStream stream = File.Create(path);
            await JsonSerializer.SerializeAsync(stream, config, jsonOptions, cancellationToken);
        }
    }

    [Injectable(InjectionType.Singleton)]
    public class ChangeHelmetVisorEditorProvider(ModConfig config, ModHelper modHelper) : IConfigEditorConfigProvider
    {
        public IEnumerable<ConfigEditorConfigRegistration> GetConfigs()
        {
            var metadata = new ModMetadata();
            var modPath = modHelper.GetAbsolutePathToModFolder();
            yield return ConfigEditorConfigRegistration.Create(
                metadata.ModGuid,
                metadata.Name,
                config,
                Path.Combine(modPath, "config.json")
            );
        }
    }
}


