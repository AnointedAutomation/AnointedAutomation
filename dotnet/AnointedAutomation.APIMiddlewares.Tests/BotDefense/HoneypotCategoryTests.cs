// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using AnointedAutomation.APIMiddleware.BotDefense;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Options;
using Xunit;

namespace AnointedAutomation.APIMiddlewares.Tests.BotDefense
{
    [Collection("Sequential")]
    public class HoneypotCategoryTests
    {

        [Fact]
        public void BadExclude_IsRejectedAtValidation()
        {
            BotDefenseOptions options = new BotDefenseOptions { Enabled = true };
            options.HoneypotPaths.Enabled = true;
            options.HoneypotPaths.Exclude.Add("no-slash");
            Assert.Throws<ArgumentException>(() => options.Validate());
        }

        [Fact]
        public void BadPaths_IsRejectedAtValidation()
        {
            BotDefenseOptions options = new BotDefenseOptions { Enabled = true };
            options.HoneypotPaths.Enabled = true;
            options.HoneypotPaths.Paths.Add("no-slash");
            Assert.Throws<ArgumentException>(() => options.Validate());
        }

        [Fact]
        public void CustomPathsAndNames_AreAddedOnTopOfEnabledCategories()
        {
            HoneypotPathOptions options = new HoneypotPathOptions();
            options.Paths.Add("/only-this");
            options.FileNames.Add("secret.txt");
            Assert.Equal(HoneypotCategory.Custom, Match(options, "/only-this/x"));
            Assert.Equal(HoneypotCategory.Custom, Match(options, "/a/secret.txt"));
            Assert.Equal(HoneypotCategory.Secrets, Match(options, "/.env"));
        }

        [Fact]
        public void Defaults_OnlySecretsIsOn()
        {
            HoneypotPathOptions options = new HoneypotPathOptions();
            Assert.True(options.Secrets);
            Assert.False(options.WordPress);
            Assert.False(options.Php);
            Assert.False(options.Recon);
            Assert.Empty(options.Exclude);
        }

        [Theory]
        [InlineData("/wp-admin", HoneypotCategory.WordPress)]
        [InlineData("/wp-login.php", HoneypotCategory.WordPress)]
        [InlineData("/xmlrpc.php", HoneypotCategory.WordPress)]
        [InlineData("/wp-content/a.php", HoneypotCategory.WordPress)]
        [InlineData("/wp-includes/x.js", HoneypotCategory.WordPress)]
        [InlineData("/blog/wlwmanifest.xml", HoneypotCategory.WordPress)]
        [InlineData("/phpmyadmin", HoneypotCategory.Php)]
        [InlineData("/cgi-bin/x", HoneypotCategory.Php)]
        [InlineData("/info.php", HoneypotCategory.Php)]
        [InlineData("/phpinfo.php", HoneypotCategory.Php)]
        [InlineData("/style.php", HoneypotCategory.Php)]
        [InlineData("/a/zwso.php", HoneypotCategory.Php)]
        [InlineData("/actuator/env", HoneypotCategory.Recon)]
        [InlineData("/debug/default/view", HoneypotCategory.Recon)]
        [InlineData("/v2/_catalog", HoneypotCategory.Recon)]
        [InlineData("/ecp/", HoneypotCategory.Recon)]
        [InlineData("/server-status", HoneypotCategory.Recon)]
        public void EachCategory_MatchesOnlyWhenItsToggleIsOn(string path, HoneypotCategory category)
        {
            HoneypotPathOptions on = new HoneypotPathOptions
            {
                Secrets = false,
                WordPress = category == HoneypotCategory.WordPress,
                Php = category == HoneypotCategory.Php,
                Recon = category == HoneypotCategory.Recon
            };
            Assert.Equal(category, Match(on, path));
            Assert.Equal(HoneypotCategory.None, Match(new HoneypotPathOptions { Secrets = false }, path));
        }

        [Fact]
        public void Exclude_WinsOverCategoriesAndCustomPaths()
        {
            HoneypotPathOptions options = new HoneypotPathOptions { WordPress = true };
            options.Paths.Add("/custom");
            options.Exclude.Add("/wp-content/uploads");
            options.Exclude.Add("/custom/ok");
            options.Exclude.Add("/.well-known");
            Assert.Equal(HoneypotCategory.None, Match(options, "/wp-content/uploads/a.png"));
            Assert.Equal(HoneypotCategory.WordPress, Match(options, "/wp-content/plugins/a.php"));
            Assert.Equal(HoneypotCategory.None, Match(options, "/custom/ok"));
            Assert.Equal(HoneypotCategory.Custom, Match(options, "/custom/bad"));
            Assert.Equal(HoneypotCategory.None, Match(options, "/.well-known/.env"));
        }

        [Theory]
        [InlineData("/wp-admin")]
        [InlineData("/wp-login.php")]
        [InlineData("/xmlrpc.php")]
        [InlineData("/wp-content/a.php")]
        [InlineData("/wp-includes/x.js")]
        [InlineData("/blog/wlwmanifest.xml")]
        [InlineData("/phpmyadmin")]
        [InlineData("/cgi-bin/x")]
        [InlineData("/info.php")]
        [InlineData("/phpinfo.php")]
        [InlineData("/style.php")]
        [InlineData("/a/zwso.php")]
        [InlineData("/actuator/env")]
        [InlineData("/debug/default/view")]
        [InlineData("/v2/_catalog")]
        [InlineData("/ecp/")]
        [InlineData("/server-status")]
        public void OtherCategories_AreOffByDefault(string path)
        {
            Assert.Equal(HoneypotCategory.None, Match(new HoneypotPathOptions(), path));
        }

        [Fact]
        public void SecretsOff_StopsMatchingSecrets()
        {
            Assert.Equal(HoneypotCategory.None, Match(new HoneypotPathOptions { Secrets = false }, "/.env"));
        }

        [Theory]
        [InlineData("/.env")]
        [InlineData("/app/.env.production")]
        [InlineData("/.git/config")]
        [InlineData("/x/.aws/credentials")]
        [InlineData("/.svn/entries")]
        [InlineData("/.vscode/sftp.json")]
        [InlineData("/.DS_Store")]
        public void Secrets_MatchByDefault(string path)
        {
            Assert.Equal(HoneypotCategory.Secrets, Match(new HoneypotPathOptions(), path));
        }

        [Fact]
        public void Validate_RejectsBadExclude()
        {
            HoneypotPathOptions options = new HoneypotPathOptions();
            options.Exclude.Add("no-slash");
            Assert.Throws<ArgumentException>(() => HoneypotMatcher.Validate(options));
        }

        [Fact]
        public void Validate_RejectsBadPath()
        {
            HoneypotPathOptions options = new HoneypotPathOptions();
            options.Paths.Add("no-slash");
            Assert.Throws<ArgumentException>(() => HoneypotMatcher.Validate(options));
        }

        [Fact]
        public void ValidHoneypotPathsAndExclusions_AreAcceptedByValidation()
        {
            BotDefenseOptions options = new BotDefenseOptions { Enabled = true };
            options.HoneypotPaths.Enabled = true;
            options.HoneypotPaths.Paths.Add("/extra-trap");
            options.HoneypotPaths.Exclude.Add("/.well-known");
            options.Validate();
        }

        [Fact]
        public async Task ZipBomb_FiresForSecretsBan_OnOrdinaryPath()
        {
            DefaultHttpContext again = await SecondHit(new HoneypotPathOptions(), "/.env", "/api/products");
            Assert.Equal("application/zip", again.Response.ContentType);
        }

        [Fact]
        public async Task ZipBomb_FiresForSecretsReturnVisit()
        {
            DefaultHttpContext again = await SecondHit(new HoneypotPathOptions(), "/.env", "/x/.env.local");
            Assert.Equal(200, again.Response.StatusCode);
            Assert.Equal("application/zip", again.Response.ContentType);
        }

        [Theory]
        [InlineData("/wp-admin")]
        [InlineData("/phpmyadmin")]
        [InlineData("/actuator/env")]
        [InlineData("/custom-trap")]
        public async Task ZipBomb_NeverFiresForBanFromNonSecretsCategory_WhateverPathReturns(string firstPath)
        {
            HoneypotPathOptions honeypot = new HoneypotPathOptions { WordPress = true, Php = true, Recon = true };
            honeypot.Paths.Add("/custom-trap");
            foreach (string later in new[] { "/.env", "/api/products", firstPath })
            {
                DefaultHttpContext again = await SecondHit(honeypot, firstPath, later);
                Assert.Equal(403, again.Response.StatusCode);
                Assert.Equal("application/json", again.Response.ContentType);
            }
        }

        private static DefaultHttpContext Hit(string path)
        {
            DefaultHttpContext context = new DefaultHttpContext();
            context.Connection.RemoteIpAddress = System.Net.IPAddress.Parse("198.51.100.20");
            context.Request.Path = path;
            context.Response.Body = new MemoryStream();
            return context;
        }

        private static HoneypotCategory Match(HoneypotPathOptions options, string path)
        {
            return new HoneypotMatcher(options).Match(new PathString(path));
        }

        private static async Task<DefaultHttpContext> SecondHit(HoneypotPathOptions honeypot, string first, string second)
        {
            BotDefenseOptions options = new BotDefenseOptions { Enabled = true };
            options.HoneypotPaths = honeypot;
            options.HoneypotPaths.Enabled = true;
            options.HoneypotPaths.ZipBombExpandedBytes = 1024 * 1024;
            options.HoneypotPaths.ZipBombOneIn = 3;
            InMemoryBanStore bans = new InMemoryBanStore(() => DateTimeOffset.UtcNow);
            BotDefenseMiddleware middleware = new BotDefenseMiddleware(ctx => Task.CompletedTask, Options.Create(options), bans, new NoCrawlers(),
                new FixedWindowRateLimiter(() => DateTimeOffset.UtcNow), max => 0);
            await middleware.InvokeAsync(Hit(first));
            DefaultHttpContext again = Hit(second);
            await middleware.InvokeAsync(again);
            return again;
        }
        private sealed class NoCrawlers : ICrawlerVerifier
        {
            public Task<bool> VerifyAsync(System.Net.IPAddress address, System.Collections.Generic.IReadOnlyList<string> hostSuffixes, CancellationToken cancellationToken)
            {
                return Task.FromResult(false);
            }
        }
    }
}
