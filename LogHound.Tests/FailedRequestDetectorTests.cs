using Xunit;
using LogHound.Core;
using System;
using System.Collections.Generic;
using System.Linq;

namespace LogHound.Tests
{
    public class FailedRequestDetectorTests
    {
        private readonly FailedRequestDetector _detector = new();
        private readonly DateTimeOffset _baseTime = new(2026, 12, 1, 10, 0, 0, TimeSpan.Zero);

        private LogEntry CreateEntry(string ip, int status, int secondsOffset)
        {
            return new LogEntry
            {
                Ip = ip,
                Status = status,
                Time = _baseTime.AddSeconds(secondsOffset)
            };
        }

        [Fact]
        public void Detect_ExactThreshold_ReturnsFinding()
        {
            var entries = new[]
            {
                CreateEntry("1.1.1.1", 401, 0),
                CreateEntry("1.1.1.1", 401, 10),
                CreateEntry("1.1.1.1", 401, 20)
            };
            var codes = new HashSet<int> { 401 };

            var result = _detector.Detect(entries, codes, 3, TimeSpan.FromSeconds(30));

            var finding = Assert.Single(result);
            Assert.Equal("1.1.1.1", finding.Ip);
            Assert.Equal(3, finding.Count);
        }

        [Fact]
        public void Detect_OneLessThanThreshold_ReturnsEmpty()
        {
            var entries = new[]
            {
                CreateEntry("1.1.1.1", 401, 0),
                CreateEntry("1.1.1.1", 401, 10)
            };
            var codes = new HashSet<int> { 401 };

            var result = _detector.Detect(entries, codes, 3, TimeSpan.FromSeconds(30));

            Assert.Empty(result);
        }

        [Fact]
        public void Detect_RecordsWiderThanWindow_ReturnsEmpty()
        {
            var entries = new[]
            {
                CreateEntry("1.1.1.1", 401, 0),
                CreateEntry("1.1.1.1", 401, 20),
                CreateEntry("1.1.1.1", 401, 40)
            };
            var codes = new HashSet<int> { 401 };

            var result = _detector.Detect(entries, codes, 3, TimeSpan.FromSeconds(30));

            Assert.Empty(result);
        }

        [Fact]
        public void Detect_TwoIps_OnlyOneHasAttack_ReturnsOneFinding()
        {
            var entries = new[]
            {
                CreateEntry("1.1.1.1", 401, 0),
                CreateEntry("1.1.1.1", 401, 10),
                CreateEntry("1.1.1.1", 401, 20),
                CreateEntry("2.2.2.2", 401, 0),
                CreateEntry("2.2.2.2", 401, 10)
            };
            var codes = new HashSet<int> { 401 };

            var result = _detector.Detect(entries, codes, 3, TimeSpan.FromSeconds(30));

            var finding = Assert.Single(result);
            Assert.Equal("1.1.1.1", finding.Ip);
        }

        [Fact]
        public void Detect_UnorderedInput_ReturnsFinding()
        {
            var entries = new[]
            {
                CreateEntry("1.1.1.1", 401, 20),
                CreateEntry("1.1.1.1", 401, 0),
                CreateEntry("1.1.1.1", 401, 10)
            };
            var codes = new HashSet<int> { 401 };

            var result = _detector.Detect(entries, codes, 3, TimeSpan.FromSeconds(30));

            var finding = Assert.Single(result);
            Assert.Equal("1.1.1.1", finding.Ip);
            Assert.Equal(0, (finding.First - _baseTime).TotalSeconds);
            Assert.Equal(20, (finding.Last - _baseTime).TotalSeconds);
        }

        [Fact]
        public void Detect_MultipleCodes_CountsTogetherAndSeparately()
        {
            var entries = new[]
            {
                CreateEntry("1.1.1.1", 401, 0),
                CreateEntry("1.1.1.1", 403, 10),
                CreateEntry("1.1.1.1", 401, 20)
            };

            var codesBoth = new HashSet<int> { 401, 403 };
            var resultBoth = _detector.Detect(entries, codesBoth, 3, TimeSpan.FromSeconds(30));
            Assert.Single(resultBoth);

            var codesOnly401 = new HashSet<int> { 401 };
            var resultOnly401 = _detector.Detect(entries, codesOnly401, 3, TimeSpan.FromSeconds(30));
            Assert.Empty(resultOnly401);
        }

        [Fact]
        public void Detect_ThresholdLessThanOne_ThrowsException()
        {
            var entries = Array.Empty<LogEntry>();
            var codes = new HashSet<int> { 401 };

            Assert.Throws<ArgumentOutOfRangeException>(() =>
                _detector.Detect(entries, codes, 0, TimeSpan.FromSeconds(30)));
        }

        [Fact]
        public void Detect_EmptyCodes_ReturnsEmptyList()
        {
            var entries = new[] { CreateEntry("1.1.1.1", 401, 0) };
            var codes = new HashSet<int>();

            var result = _detector.Detect(entries, codes, 1, TimeSpan.FromSeconds(30));

            Assert.Empty(result);
        }
    }
}