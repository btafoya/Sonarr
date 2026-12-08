using System.Collections.Generic;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Subtitles;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.Subtitles
{
    // Subtitle names taken from OpenSubtitles' English list for Breaking Bad season 1
    [TestFixture]
    public class CaptionMatcherFixture : CoreTest
    {
        private static readonly List<OpenSubtitle> Subtitles = new()
        {
            Sub(1, "Breaking Bad S01E01 Pilot.DVDRip.NonHI.cc.en.SNY"),
            Sub(2, "Breaking Bad S01E02 Cat's In the Bag... 720p h264-CtrlHD", hearingImpaired: true),
            Sub(3, "Breaking.Bad.S01E03.1080p.BluRay.ReEnc-DeeJayAhmed"),
            Sub(4, "Breaking.Bad.S01E04.1080p.BluRay.ReEnc-DeeJayAhmed"),
            Sub(4, "Breaking.Bad.S01E04.Cancer.Man.HDTV-LOL")
        };

        private static OpenSubtitle Sub(int episode, string release, bool hearingImpaired = false)
        {
            return new OpenSubtitle
            {
                Release = release,
                FileNames = new List<string>(),
                HearingImpaired = hearingImpaired,
                SeasonNumber = 1,
                EpisodeNumber = episode
            };
        }

        private static HashSet<(int Season, int Episode)> Episodes(params int[] episodes)
        {
            var set = new HashSet<(int Season, int Episode)>();

            foreach (var episode in episodes)
            {
                set.Add((1, episode));
            }

            return set;
        }

        [Test]
        public void should_match_exact_episode_release()
        {
            var match = CaptionMatcher.Match("Breaking.Bad.S01E03.1080p.BluRay.ReEnc-DeeJayAhmed", Episodes(3), Subtitles);

            match.Match.Should().Be(CaptionMatchType.Exact);
            match.Available.Should().Be(1);
            match.EpisodesWithSubtitles.Should().Be(1);
        }

        [Test]
        public void should_only_consider_subtitles_for_the_releases_episodes()
        {
            var match = CaptionMatcher.Match("Breaking.Bad.S01E05.1080p.BluRay.ReEnc-DeeJayAhmed", Episodes(5), Subtitles);

            match.Match.Should().Be(CaptionMatchType.None);
            match.Available.Should().Be(0);
        }

        [Test]
        public void should_match_season_pack_by_group_and_count_episodes()
        {
            var match = CaptionMatcher.Match("Breaking.Bad.S01.1080p.BluRay.ReEnc-DeeJayAhmed", Episodes(1, 2, 3, 4, 5, 6, 7), Subtitles);

            match.Match.Should().Be(CaptionMatchType.Close);
            match.EpisodesWithSubtitles.Should().Be(4);
            match.EpisodeCount.Should().Be(7);
            match.Available.Should().Be(5);
        }

        [Test]
        public void should_report_hearing_impaired_match()
        {
            var match = CaptionMatcher.Match("Breaking.Bad.S01E02.720p.HDTV.h264-CtrlHD", Episodes(2), Subtitles);

            match.Match.Should().NotBe(CaptionMatchType.None);
            match.HearingImpaired.Should().BeTrue();
        }
    }
}
