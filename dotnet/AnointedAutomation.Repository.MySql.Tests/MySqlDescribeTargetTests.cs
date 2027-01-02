// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
// Copyright 2024 Anointed Automation Corporation. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me
// Stewarded by Alexander Fields

using AnointedAutomation.Logging;
using AnointedAutomation.Repository.MySql;
using Microsoft.EntityFrameworkCore;
using Moq;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Threading.Tasks;
using Xunit;

namespace AnointedAutomation.Repository.MySql.Tests
{

    /// <summary>2026-10-28 logging audit: connection failures name the target, never the credentials.</summary>
    [Collection("MySqlHelperLogs")]
    public class MySqlDescribeTargetTests
    {

        [Fact]
        public void DescribeTarget_EmptyOrBroken_NeverThrows()
        {
            Assert.Equal("(no connection string)", MySqlHelper.DescribeTarget(null));
            Assert.Equal("(unparseable connection string)", MySqlHelper.DescribeTarget("no-equals-sign"));
        }
        [Fact]
        public void DescribeTarget_NamesDatabaseServerAndPort_WithoutCredentials()
        {
            string cs = MySqlHelper.ConnectionStringBuilder("db.example.test", "shop", "admin", "s3cret-pass", 3307);

            string described = MySqlHelper.DescribeTarget(cs);

            Assert.Equal("database 'shop' on server 'db.example.test:3307'", described);
            Assert.DoesNotContain("s3cret-pass", described);
            Assert.DoesNotContain("admin", described);
        }

        [Fact]
        public void DescribeTarget_Unparseable_LogsAWarningWithoutTheConnectionString()
        {
            using (LogStoreCapture logs = LogStoreCapture.Start())
            {
                MySqlHelper.DescribeTarget("secret-no-equals-sign");

                LogMessage log = Assert.Single(logs.OfLevel(MessageType.Warning));
                Assert.NotNull(log.ExceptionType);
                Assert.NotNull(log.Message);
                Assert.DoesNotContain("secret-no-equals-sign", log.Message.Split('\n')[0]);
            }
        }
    }
}
