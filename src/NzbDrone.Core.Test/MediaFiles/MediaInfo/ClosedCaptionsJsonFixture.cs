using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.MediaFiles.MediaInfo;

namespace NzbDrone.Core.Test.MediaFiles.MediaInfo
{
    [TestFixture]
    public class ClosedCaptionsJsonFixture
    {
        [TestCase(@"{""streams"":[{""index"":0,""codec_type"":""video"",""closed_captions"":1}]}", 0, true)]
        [TestCase(@"{""streams"":[{""index"":0,""codec_type"":""video"",""closed_captions"":0}]}", 0, false)]
        [TestCase(@"{""streams"":[{""index"":0,""closed_captions"":0},{""index"":1,""closed_captions"":1}]}", 1, true)]
        [TestCase(@"{""streams"":[{""index"":0}]}", 0, false)]
        [TestCase("", 0, false)]
        [TestCase(@"{""streams"":[{""index"":0,""closed_captions"":1}]}", null, false)]
        public void should_read_closed_captions_from_ffprobe_json(string json, int? index, bool expected)
        {
            VideoFileInfoReader.HasClosedCaptions(json, index).Should().Be(expected);
        }
    }
}
