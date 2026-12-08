using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.Parser;

namespace NzbDrone.Core.Subtitles
{
    public enum CaptionMatchType
    {
        None,

        // Same release group, different quality (timing usually still fits)
        Group,

        // Same release group and quality (source + resolution + remux)
        Close,

        // Same release name (word order/punctuation ignored)
        Exact
    }

    public class CaptionMatch
    {
        public CaptionMatchType Match { get; set; }
        public string Subtitle { get; set; }
        public bool HearingImpaired { get; set; }
        public int DownloadCount { get; set; }
        public int Available { get; set; }

        // Episodes in the release that have at least one subtitle (useful for season packs)
        public int EpisodesWithSubtitles { get; set; }
        public int EpisodeCount { get; set; }
    }

    public static class CaptionMatcher
    {
        private static readonly Regex Extension = new(@"\.(srt|sub|ass|ssa|vtt|idx|mkv|mp4|m4v|avi)$", RegexOptions.IgnoreCase | RegexOptions.Compiled);

        // Language / hearing-impaired suffixes uploaders append to the release name: "_eng", ".en.sdh", ".Eng.HI"
        private static readonly Regex Suffixes = new(@"(?:[._ -](?:en|eng|english|hi|sdh|cc|srt|subs?))+$", RegexOptions.IgnoreCase | RegexOptions.Compiled);
        private static readonly Regex WordRegex = new(@"[a-z0-9]+", RegexOptions.Compiled);

        // Matches against the subtitles of the release's own episodes only
        public static CaptionMatch Match(string releaseTitle, ICollection<(int Season, int Episode)> episodes, List<OpenSubtitle> subtitles)
        {
            var candidates = subtitles.Where(s => episodes.Contains((s.SeasonNumber, s.EpisodeNumber))).ToList();
            var result = Match(releaseTitle, candidates);

            result.EpisodeCount = episodes.Count;
            result.EpisodesWithSubtitles = candidates.Select(s => (s.SeasonNumber, s.EpisodeNumber)).Distinct().Count();

            return result;
        }

        public static CaptionMatch Match(string releaseTitle, List<OpenSubtitle> subtitles)
        {
            var result = new CaptionMatch { Available = subtitles.Count };

            if (releaseTitle.IsNullOrWhiteSpace())
            {
                return result;
            }

            var release = new Candidate(releaseTitle);

            var best = subtitles
                .SelectMany(s => new[] { s.Release }.Concat(s.FileNames).Where(n => n.IsNotNullOrWhiteSpace()).Select(n => (Subtitle: s, Name: n)))
                .Select(c => (c.Subtitle, c.Name, Match: Compare(release, new Candidate(c.Name))))
                .Where(c => c.Match != CaptionMatchType.None)
                .OrderByDescending(c => c.Match)
                .ThenByDescending(c => c.Subtitle.HearingImpaired)
                .ThenByDescending(c => c.Subtitle.DownloadCount)
                .FirstOrDefault();

            if (best.Subtitle != null)
            {
                result.Match = best.Match;
                result.Subtitle = best.Name;
                result.HearingImpaired = best.Subtitle.HearingImpaired;
                result.DownloadCount = best.Subtitle.DownloadCount;
            }

            return result;
        }

        private static CaptionMatchType Compare(Candidate release, Candidate subtitle)
        {
            if (release.Words.Count > 0 && release.Words.SetEquals(subtitle.Words))
            {
                return CaptionMatchType.Exact;
            }

            if (release.Group.IsNullOrWhiteSpace() || !release.Group.EqualsIgnoreCase(subtitle.Group))
            {
                return CaptionMatchType.None;
            }

            return release.Quality == subtitle.Quality && release.Quality != Qualities.Quality.Unknown
                ? CaptionMatchType.Close
                : CaptionMatchType.Group;
        }

        private class Candidate
        {
            public Candidate(string name)
            {
                var cleaned = Suffixes.Replace(Extension.Replace(name.Trim(), string.Empty), string.Empty);

                Words = WordRegex.Matches(cleaned.ToLowerInvariant()).Select(m => m.Value).ToHashSet();
                Group = ReleaseGroupParser.ParseReleaseGroup(cleaned);
                Quality = QualityParser.ParseQuality(cleaned).Quality;
            }

            public HashSet<string> Words { get; }
            public string Group { get; }
            public Qualities.Quality Quality { get; }
        }
    }
}
