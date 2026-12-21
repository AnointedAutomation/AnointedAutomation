// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using Xunit;

namespace AnointedAutomation.Compliance.Tests
{
    /// <summary>Exact default wire output captured at fa082d65 before member ordering.</summary>
    public class WireOrderTests
    {
        [Fact]
        public void Serialize_Finding_PreservesWireOrder()
        {
            const string systemJson = """{"RuleId":"","Message":"","FilePath":"","line":0,"severity":0,"Remediation":""}""";
            const string newtonsoftJson = """{"ruleId":"","message":"","filePath":"","line":0,"severity":0,"remediation":""}""";
            global::AnointedAutomation.Compliance.Finding model = new global::AnointedAutomation.Compliance.Finding();

            Assert.Equal(systemJson, System.Text.Json.JsonSerializer.Serialize(model));
            Assert.Equal(newtonsoftJson, Newtonsoft.Json.JsonConvert.SerializeObject(model));
        }

        [Fact]
        public void Serialize_ScanScope_PreservesWireOrder()
        {
            const string systemJson = """{"ExcludePatterns":[],"ExcludedPaths":[],"OversizedFiles":[],"UnreadableFiles":[],"maxScannedFiles":0}""";
            const string newtonsoftJson = """{"excludePatterns":[],"excludedPaths":[],"oversizedFiles":[],"unreadableFiles":[],"maxScannedFiles":0}""";
            global::AnointedAutomation.Compliance.ScanScope model = new global::AnointedAutomation.Compliance.ScanScope();

            Assert.Equal(systemJson, System.Text.Json.JsonSerializer.Serialize(model));
            Assert.Equal(newtonsoftJson, Newtonsoft.Json.JsonConvert.SerializeObject(model));
        }
    }
}
