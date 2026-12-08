using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.Configuration;
using Sonarr.Http;
using Sonarr.Http.REST;
using Sonarr.Http.REST.Attributes;

namespace Sonarr.Api.V5.Settings;

[V5ApiController("settings/captions")]
public class CaptionsSettingsController : SettingsController<CaptionsSettingsResource>
{
    private const string Mask = "********";

    private readonly IConfigService _configService;

    public CaptionsSettingsController(IConfigFileProvider configFileProvider, IConfigService configService)
        : base(configFileProvider, configService)
    {
        _configService = configService;
    }

    [RestPutById]
    [Consumes("application/json")]
    [Produces("application/json")]
    public override Results<Accepted<CaptionsSettingsResource>, NotFound> SaveSettings([FromBody] CaptionsSettingsResource resource)
    {
        // The key is never sent back in plain text; an unchanged mask keeps the stored key
        if (resource.OpenSubtitlesApiKey == Mask)
        {
            resource.OpenSubtitlesApiKey = _configService.OpenSubtitlesApiKey;
        }

        return base.SaveSettings(resource);
    }

    protected override CaptionsSettingsResource ToResource(IConfigFileProvider configFile, IConfigService model)
    {
        return new CaptionsSettingsResource
        {
            OpenSubtitlesApiKey = model.OpenSubtitlesApiKey.IsNullOrWhiteSpace() ? "" : Mask
        };
    }
}

public class CaptionsSettingsResource : RestResource
{
    public string? OpenSubtitlesApiKey { get; set; }
}
