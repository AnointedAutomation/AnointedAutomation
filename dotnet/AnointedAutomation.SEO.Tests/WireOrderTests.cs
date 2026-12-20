// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using Xunit;

namespace AnointedAutomation.SEO.Tests
{
    /// <summary>Exact default wire output captured at fa082d65 before member ordering.</summary>
    public class WireOrderTests
    {
        [Fact]
        public void Serialize_MetaCheckOptions_PreservesWireOrder()
        {
            const string expected = """{"titleMaxLength":60,"titleMinLength":30,"descriptionMaxLength":155,"descriptionMinLength":70,"requireOpenGraph":true,"requireTwitterCard":false}""";
            global::AnointedAutomation.SEO.Meta.MetaCheckOptions model = new global::AnointedAutomation.SEO.Meta.MetaCheckOptions();

            Assert.Equal(expected, System.Text.Json.JsonSerializer.Serialize(model));
            Assert.Equal(expected, Newtonsoft.Json.JsonConvert.SerializeObject(model));
        }

        [Fact]
        public void Serialize_PageAuditOptions_PreservesWireOrder()
        {
            const string expected = """{"Source":null,"Urls":null,"MaxPages":25,"Concurrency":4}""";
            global::AnointedAutomation.SEO.Audit.PageAuditOptions model = new global::AnointedAutomation.SEO.Audit.PageAuditOptions();

            Assert.Equal(expected, System.Text.Json.JsonSerializer.Serialize(model));
            Assert.Equal(expected, Newtonsoft.Json.JsonConvert.SerializeObject(model));
        }

        [Fact]
        public void Serialize_RepositoryAuditOptions_PreservesWireOrder()
        {
            const string expected = """{"ExcludeDirectories":[".git",".hg",".svn",".next",".nuxt",".output",".svelte-kit",".astro",".turbo",".cache","node_modules","bower_components","vendor","bin","obj","dist","build","out","coverage","target",".venv","venv","__pycache__","Pods"],"BaseUrl":null,"MaxFiles":50000,"FeedPaths":["openai.json","feed.json","products.jsonl"]}""";
            global::AnointedAutomation.SEO.Audit.RepositoryAuditOptions model = new global::AnointedAutomation.SEO.Audit.RepositoryAuditOptions();

            Assert.Equal(expected, System.Text.Json.JsonSerializer.Serialize(model));
            Assert.Equal(expected, Newtonsoft.Json.JsonConvert.SerializeObject(model));
        }

        [Fact]
        public void Serialize_SeoAuditOptions_PreservesWireOrder()
        {
            const string expected = """{"RobotsPath":"/robots.txt","LlmsPath":"/llms.txt","LlmsJsonPath":"/llms.json","SitemapPath":"/sitemap.xml","FeedPaths":["/openai.json","/feed.json","/products.jsonl"],"CheckMarkdown":true,"MaxPageBytes":400000,"MaxFileBytes":4000000,"MaxSitemapBytes":52428800,"MaxRedirects":5,"MaxUrls":50,"Concurrency":4,"CheckLinks":true,"AllowPrivateHosts":false,"ResolveHost":null,"Handler":null}""";
            global::AnointedAutomation.SEO.Audit.SeoAuditOptions model = new global::AnointedAutomation.SEO.Audit.SeoAuditOptions();

            Assert.Equal(expected, System.Text.Json.JsonSerializer.Serialize(model));
            Assert.Equal(expected, Newtonsoft.Json.JsonConvert.SerializeObject(model));
        }
    }
}
