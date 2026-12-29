using ChangeHelmetVisorServer.Models;
using SPTarkov.Common.Models.Logging;
using SPTarkov.DI.Annotations;
using SPTarkov.Server.Core.DI;
using SPTarkov.Server.Core.Helpers.Items;
using SPTarkov.Server.Core.Helpers.Profile;
using SPTarkov.Server.Core.Models.Common;
using SPTarkov.Server.Core.Models.Eft.Common.Tables;
using SPTarkov.Server.Core.Models.Enums;
using SPTarkov.Server.Core.Models.Spt.Mod;
using SPTarkov.Server.Core.Models.Spt.Tables;
using SPTarkov.Server.Core.Services.Items;
using SPTarkov.Server.Core.Services.Locales;
using SPTarkov.Server.Core.Utils;
using SPTarkov.Server.Core.Utils.Cloners;

namespace ChangeHelmetVisorServer;

public record ModMetadata : IModMetadata
{
    public string ModGuid { get; init; } = "com.trinagan.ChangeHelmetVisor";
    public string Name { get; init; } = "Change Helmet Visor";
    public string Author { get; init; } = "Trinagan";
    public List<string>? Contributors { get; init; }
    public SemanticVersioning.Version Version { get; init; } = new("4.0.0");
    public SemanticVersioning.Range SptVersion { get; init; } = new("~5.0.1");
    public List<string>? Incompatibilities { get; init; }
    public Dictionary<string, SemanticVersioning.Range>? ModDependencies { get; init; }
    public string? Url { get; init; }
    public string License { get; init; } = "MIT";
    public bool HasPrepatcher { get; init; }
}

[Injectable(TypePriority = OnLoadOrder.PostLoad + 999)]
public class ChangeHelmetVisorServer(
    ISptLogger<ChangeHelmetVisorServer> logger,
    ISptLogger<ItemHelper> logger2,
    TemplateTable templateTable,
    RandomUtil randomUtil,
    HandbookHelper handbookHelper,
    ItemBaseClassService itemBaseClassService,
    ItemFilterService itemFilterService,
    ServerLocalisationService serverLocalisationService,
    LocaleService localeService,
    ICloner cloner,
    ModConfig config
    )
    : IOnLoad
{
    public Task OnLoadAsync(CancellationToken cancellationToken)
    {
        var faceShields = FindAllFaceShieldHelmets();
        var items = templateTable.Items;

        logger.Info($"[Change Helmet Visor] Initialising changes...");

        if (config.AllFaceShields == true)
        {
            ChangeAllHelmetsVisorProperties(config, faceShields, items);
        }
        else
        {
            ChangeSpecificHelmetsVisors(config, faceShields, items);
        }

        return Task.CompletedTask;
    }

    private void ChangeAllHelmetsVisorProperties(ModConfig config, List<String> faceShields, Dictionary<MongoId, TemplateItem> items)
    {
        try
        {
            if (string.Equals(config.MaskType, "Wide", StringComparison.InvariantCultureIgnoreCase) || string.Equals(config.MaskType, "Narrow", StringComparison.InvariantCultureIgnoreCase) || string.Equals(config.MaskType, "NoMask", StringComparison.InvariantCultureIgnoreCase))
            {
                foreach (var faceShield in faceShields)
                {
                    var faceShieldProperties = items.TryGetValue(faceShield, out var faceShieldProperty);

                    if (faceShieldProperty?.Properties == null)
                    {
                        return;
                    }

                    faceShieldProperty.Properties.FaceShieldMask = config.MaskType;
                }
                logger.Success($"[Change Helmet Visor] Changed the visor of all {faceShields.Count()} face shields to '{config.MaskType}'");
            }
            else
            {
                logger.Warning($"[Change Helmet Visor] Incorrect 'MaskType' property '{config.MaskType}' in config.json. Skipping the changes");
            }
        }
        catch (Exception ex)
        {
            logger.Error($"[Change Helmet Visor] Could not load the helmet properties {ex.Message}");
        }
    }

    private void ChangeSpecificHelmetsVisors(ModConfig config, List<String> faceShields, Dictionary<MongoId, TemplateItem> items)
    {
        try
        {
            foreach (var faceShield in config.SpecificFaceShields)
            {
                var faceShieldId = faceShield.Key;
                var faceShieldMaskaType = faceShield.Value;
                if (faceShields.Contains(faceShieldId))
                {
                    var faceShieldProperties = items.TryGetValue(faceShieldId, out var faceShieldProperty);
                    if (faceShieldProperty?.Properties == null)
                    {
                        return;
                    }
                    else
                    {
                        if (string.Equals(faceShieldMaskaType, "Wide", StringComparison.InvariantCultureIgnoreCase) || string.Equals(faceShieldMaskaType, "Narrow", StringComparison.InvariantCultureIgnoreCase) || string.Equals(faceShieldMaskaType, "NoMask", StringComparison.InvariantCultureIgnoreCase))
                        {
                            faceShieldProperty.Properties.FaceShieldMask = faceShieldMaskaType;
                            logger.Success($"[Change Helmet Visor] Changed the visor for '{faceShieldProperty.Name}' to '{faceShieldMaskaType}'");
                        }
                        else
                        {
                            logger.Warning($"[Change Helmet Visor] Incorrect entry '{faceShieldMaskaType}' inside the config.json under 'SpecificFaceShields' for '{faceShieldProperty.Name}' with id '{faceShieldId}'. Face shield will be skipped");
                        }
                    }
                }
                else
                {
                    logger.Warning($"[Change Helmet Visor] Provided ID '{faceShieldId}' is not a face shield, or it does not use a visor! Please provide an id for a valid face shield with a visor");
                }
            }
        }
        catch (Exception ex)
        {
            logger.Error($"[Change Helmet Visor] Could not load the helmet properties {ex.Message}");
        }
    }

    private List<String> FindAllFaceShieldHelmets()
    {
        var items = templateTable.Items;
        var faceShieldHelmets = new List<String>();
        var itemHelper = new ItemHelper(logger2, templateTable, randomUtil, handbookHelper, itemBaseClassService, itemFilterService, serverLocalisationService, localeService, cloner);

        foreach (var item in items.Values)
        {
            if ((itemHelper.IsOfBaseclass(item.Id, BaseClasses.ARMORED_EQUIPMENT) || itemHelper.IsOfBaseclass(item.Id, BaseClasses.FACE_COVER)) && item.Properties?.FaceShieldComponent == true)
            {
                faceShieldHelmets.Add(item.Id);
            }
        }
        return faceShieldHelmets;
    }
}