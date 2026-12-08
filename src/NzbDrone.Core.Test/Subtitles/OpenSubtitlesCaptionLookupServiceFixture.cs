using System;
using System.Collections.Generic;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Common.Cache;
using NzbDrone.Common.Http;
using NzbDrone.Core.Configuration;
using NzbDrone.Core.Subtitles;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Test.Common;

namespace NzbDrone.Core.Test.Subtitles
{
    [TestFixture]
    public class OpenSubtitlesCaptionLookupServiceFixture : CoreTest<OpenSubtitlesCaptionLookupService>
    {
        private const string Page = "{\"total_pages\":2,\"data\":[{\"attributes\":{\"release\":\"Breaking.Bad.S01E03.1080p.BluRay.ReEnc-DeeJayAhmed\",\"hearing_impaired\":true,\"download_count\":7,\"feature_details\":{\"season_number\":1,\"episode_number\":3},\"files\":[{\"file_name\":\"a.srt\"}]}}]}";

        private readonly List<HttpRequest> _requests = new();

        [SetUp]
        public void Setup()
        {
            _requests.Clear();
            Mocker.SetConstant<ICacheManager>(Mocker.Resolve<CacheManager>());
            Mocker.GetMock<IConfigService>().SetupGet(s => s.OpenSubtitlesApiKey).Returns("key");

            Mocker.GetMock<IHttpClient>()
                  .Setup(s => s.Get<OpenSubtitlesSearchResource>(It.IsAny<HttpRequest>()))
                  .Callback<HttpRequest>(r => _requests.Add(r))
                  .Returns<HttpRequest>(r => new HttpResponse<OpenSubtitlesSearchResource>(new HttpResponse(r, new HttpHeader(), Page)));
        }

        [Test]
        public void should_request_all_pages_of_season_with_canonical_params()
        {
            var subtitles = Subject.GetSubtitles(1396, "tt0903747", 1, "en");

            subtitles.Should().HaveCount(2);
            subtitles[0].SeasonNumber.Should().Be(1);
            subtitles[0].EpisodeNumber.Should().Be(3);
            subtitles[0].HearingImpaired.Should().BeTrue();

            _requests.Should().HaveCount(2);
            _requests[0].Url.Query.Should().Be("languages=en&parent_tmdb_id=1396&season_number=1&type=episode");
            _requests[1].Url.Query.Should().Be("languages=en&page=2&parent_tmdb_id=1396&season_number=1&type=episode");
            _requests[0].Headers.Get("Api-Key").Should().Be("key");
        }

        [Test]
        public void should_use_parent_imdb_id_when_no_tmdb_id()
        {
            Subject.GetSubtitles(0, "tt0903747", 1, "en");

            _requests[0].Url.Query.Should().Be("languages=en&parent_imdb_id=0903747&season_number=1&type=episode");
        }

        [Test]
        public void should_cache_per_season()
        {
            Subject.GetSubtitles(1396, null, 1, "en");
            Subject.GetSubtitles(1396, null, 1, "en");

            _requests.Should().HaveCount(2);
        }

        [Test]
        public void should_return_null_without_api_key()
        {
            Mocker.GetMock<IConfigService>().SetupGet(s => s.OpenSubtitlesApiKey).Returns("");

            Subject.GetSubtitles(1396, null, 1, "en").Should().BeNull();
            _requests.Should().BeEmpty();
        }

        [Test]
        public void should_return_null_and_not_cache_on_failure()
        {
            Mocker.GetMock<IHttpClient>()
                  .Setup(s => s.Get<OpenSubtitlesSearchResource>(It.IsAny<HttpRequest>()))
                  .Throws(new Exception("boom"));

            Subject.GetSubtitles(1396, null, 1, "en").Should().BeNull();
            Subject.GetSubtitles(1396, null, 1, "en").Should().BeNull();

            Mocker.GetMock<IHttpClient>().Verify(s => s.Get<OpenSubtitlesSearchResource>(It.IsAny<HttpRequest>()), Times.Exactly(2));
            ExceptionVerification.ExpectedWarns(2);
        }
    }
}
