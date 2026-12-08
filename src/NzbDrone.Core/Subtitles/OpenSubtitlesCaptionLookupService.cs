using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json;
using NLog;
using NzbDrone.Common.Cache;
using NzbDrone.Common.Extensions;
using NzbDrone.Common.Http;
using NzbDrone.Core.Configuration;

namespace NzbDrone.Core.Subtitles
{
    public interface ICaptionLookupService
    {
        // All subtitles OpenSubtitles lists for the season in the language. Null when unknown (no key / lookup failed).
        List<OpenSubtitle> GetSubtitles(int seriesTmdbId, string seriesImdbId, int seasonNumber, string language);
    }

    public class OpenSubtitle
    {
        public string Release { get; set; }
        public List<string> FileNames { get; set; }
        public bool HearingImpaired { get; set; }
        public int DownloadCount { get; set; }
        public int SeasonNumber { get; set; }
        public int EpisodeNumber { get; set; }
    }

    public class OpenSubtitlesCaptionLookupService : ICaptionLookupService
    {
        private const string BaseUrl = "https://api.opensubtitles.com/api/v1";
        private const int MaxPages = 10;
        private static readonly TimeSpan CacheTtl = TimeSpan.FromHours(24);

        private readonly IHttpClient _httpClient;
        private readonly IConfigService _configService;
        private readonly ICached<List<OpenSubtitle>> _cache;
        private readonly Logger _logger;

        public OpenSubtitlesCaptionLookupService(IHttpClient httpClient, IConfigService configService, ICacheManager cacheManager, Logger logger)
        {
            _httpClient = httpClient;
            _configService = configService;
            _cache = cacheManager.GetCache<List<OpenSubtitle>>(GetType());
            _logger = logger;
        }

        public List<OpenSubtitle> GetSubtitles(int seriesTmdbId, string seriesImdbId, int seasonNumber, string language)
        {
            var apiKey = _configService.OpenSubtitlesApiKey;
            var imdbNumber = seriesImdbId?.TrimStart('t');

            if (apiKey.IsNullOrWhiteSpace() || (seriesTmdbId <= 0 && imdbNumber.IsNullOrWhiteSpace()))
            {
                return null;
            }

            try
            {
                // A throwing fetch isn't cached, so failures are retried on the next lookup
                return _cache.Get($"{seriesTmdbId}:{imdbNumber}:{seasonNumber}:{language}",
                    () => Fetch(apiKey, seriesTmdbId, imdbNumber, seasonNumber, language),
                    CacheTtl);
            }
            catch (Exception ex)
            {
                _logger.Warn(ex, "OpenSubtitles lookup failed for TMDb {0} season {1}", seriesTmdbId, seasonNumber);

                return null;
            }
        }

        private List<OpenSubtitle> Fetch(string apiKey, int seriesTmdbId, string imdbNumber, int seasonNumber, string language)
        {
            var subtitles = new List<OpenSubtitle>();
            var totalPages = 1;

            for (var page = 1; page <= totalPages && page <= MaxPages; page++)
            {
                // OpenSubtitles 301-redirects non-canonical URLs: params must be alphabetical and page=1 omitted
                var builder = new HttpRequestBuilder(BaseUrl)
                    .Resource("/subtitles")
                    .SetHeader("Api-Key", apiKey)
                    .Accept(HttpAccept.Json)
                    .WithRateLimit(0.25)
                    .AddQueryParam("languages", language);

                if (page > 1)
                {
                    builder.AddQueryParam("page", page);
                }

                if (seriesTmdbId > 0)
                {
                    builder.AddQueryParam("parent_tmdb_id", seriesTmdbId);
                }
                else
                {
                    builder.AddQueryParam("parent_imdb_id", imdbNumber);
                }

                builder.AddQueryParam("season_number", seasonNumber)
                       .AddQueryParam("type", "episode");

                var resource = _httpClient.Get<OpenSubtitlesSearchResource>(builder.Build()).Resource;

                totalPages = resource?.TotalPages ?? 1;

                subtitles.AddRange((resource?.Data ?? new List<OpenSubtitlesItemResource>())
                    .Where(d => d.Attributes?.FeatureDetails != null)
                    .Select(d => new OpenSubtitle
                    {
                        Release = d.Attributes.Release,
                        FileNames = d.Attributes.Files?.Select(f => f.FileName).ToList() ?? new List<string>(),
                        HearingImpaired = d.Attributes.HearingImpaired,
                        DownloadCount = d.Attributes.DownloadCount,
                        SeasonNumber = d.Attributes.FeatureDetails.SeasonNumber,
                        EpisodeNumber = d.Attributes.FeatureDetails.EpisodeNumber
                    }));
            }

            return subtitles;
        }
    }

    public class OpenSubtitlesSearchResource
    {
        [JsonProperty("total_pages")]
        public int TotalPages { get; set; }

        [JsonProperty("data")]
        public List<OpenSubtitlesItemResource> Data { get; set; }
    }

    public class OpenSubtitlesItemResource
    {
        [JsonProperty("attributes")]
        public OpenSubtitlesAttributesResource Attributes { get; set; }
    }

    public class OpenSubtitlesAttributesResource
    {
        [JsonProperty("release")]
        public string Release { get; set; }

        [JsonProperty("hearing_impaired")]
        public bool HearingImpaired { get; set; }

        [JsonProperty("download_count")]
        public int DownloadCount { get; set; }

        [JsonProperty("feature_details")]
        public OpenSubtitlesFeatureResource FeatureDetails { get; set; }

        [JsonProperty("files")]
        public List<OpenSubtitlesFileResource> Files { get; set; }
    }

    public class OpenSubtitlesFeatureResource
    {
        [JsonProperty("season_number")]
        public int SeasonNumber { get; set; }

        [JsonProperty("episode_number")]
        public int EpisodeNumber { get; set; }
    }

    public class OpenSubtitlesFileResource
    {
        [JsonProperty("file_name")]
        public string FileName { get; set; }
    }
}
