using Xunit;
using LogHound.Core;
using System;

namespace LogHound.Tests
{
    public class LogParserTests
    {
        [Theory]
        [InlineData("192.168.1.5 - - [01/Dec/2026:10:15:32 +0300] \"GET /index.html HTTP/1.1\" 200 1024", "192.168.1.5", "GET", "/index.html", 200)]
        [InlineData("10.0.0.7 - - [01/Dec/2026:10:16:01 +0300] \"POST /login HTTP/1.1\" 401 512", "10.0.0.7", "POST", "/login", 401)]
        public void Parse_ValidString_ReturnsFilledLogEntry(string validLine, string expectedIp, string expectedMethod, string expectedPath, int expectedStatus)
        {
            var result = LogParser.Parse(validLine);

            Assert.NotNull(result);
            Assert.Equal(expectedIp, result.Ip);
            Assert.Equal(expectedMethod, result.Method);
            Assert.Equal(expectedPath, result.Path);
            Assert.Equal(expectedStatus, result.Status);
            Assert.NotEqual(default(DateTimeOffset), result.Time);
        }

        [Theory]
        [InlineData("")]
        [InlineData(" ")]
        [InlineData("     ")]
        [InlineData("\t")]
        [InlineData("\n")]
        [InlineData(null)]
        public void Parse_EmptyOrWhitespaceString_ReturnsNull(string invalidLine)
        {
            var result = LogParser.Parse(invalidLine);
            Assert.Null(result);
        }

        [Theory]
        [InlineData("это не строка лога")]
        [InlineData("Hello World!")]
        [InlineData("192.168.1.5 просто текст")]
        [InlineData("GET /index.html")]
        public void Parse_RandomText_ReturnsNull(string invalidLine)
        {
            var result = LogParser.Parse(invalidLine);
            Assert.Null(result);
        }

        [Theory]
        [InlineData("192.168.1.5 - - [01/Dec/2026:10:15:32 +0300] \"GET /index.html HTTP/1.1\" 200")]
        [InlineData("192.168.1.5 - - [01/Dec/2026:10:15:32 +0300] \"GET /index.html HTTP/1.1\"")]
        [InlineData("192.168.1.5 - - [01/Dec/2026:10:15:32 +0300]")]
        [InlineData("192.168.1.5 - - ")]
        [InlineData("192.168.1.5 - - [01/Dec/2026:10:15:32 +0300] \"GET /index.html HTTP/1.1\" 200 ")]
        public void Parse_TruncatedString_ReturnsNull(string invalidLine)
        {
            var result = LogParser.Parse(invalidLine);
            Assert.Null(result);
        }

        [Fact]
        public void Parse_InvalidIp_ReturnsNull()
        {
            string line = "abc.def.ghi.jkl - - [01/Dec/2026:10:15:32 +0300] \"GET /index.html HTTP/1.1\" 200 1024";
            Assert.Null(LogParser.Parse(line));
        }

        [Fact]
        public void Parse_InvalidDate_ReturnsNull()
        {
            string line = "192.168.1.5 - - [01/XYZ/2026:10:15:32 +0300] \"GET /index.html HTTP/1.1\" 200 1024";
            Assert.Null(LogParser.Parse(line));
        }

        [Fact]
        public void Parse_MissingQuotes_ReturnsNull()
        {
            string line = "192.168.1.5 - - [01/Dec/2026:10:15:32 +0300] GET /index.html HTTP/1.1\" 200 1024";
            Assert.Null(LogParser.Parse(line));
        }

        [Fact]
        public void Parse_TooManyQuotes_ReturnsNull()
        {
            string line = "192.168.1.5 - - [01/Dec/2026:10:15:32 +0300] \"GET \"/index.html\" HTTP/1.1\" 200 1024";
            Assert.Null(LogParser.Parse(line));
        }

        [Fact]
        public void Parse_InvalidStatus_ReturnsNull()
        {
            string line = "192.168.1.5 - - [01/Dec/2026:10:15:32 +0300] \"GET /index.html HTTP/1.1\" OK 1024";
            Assert.Null(LogParser.Parse(line));
        }

        [Fact]
        public void Parse_InvalidSize_ReturnsNull()
        {
            string line = "192.168.1.5 - - [01/Dec/2026:10:15:32 +0300] \"GET /index.html HTTP/1.1\" 200 1Kb";
            Assert.Null(LogParser.Parse(line));
        }
    }
}