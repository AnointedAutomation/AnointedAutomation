// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
// Copyright 2024 Anointed Automation Corporation. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me
// Stewarded by Alexander Fields

using AnointedAutomation.Logging;
using AnointedAutomation.Logging.Buffers;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Expressions;
using System.Threading.Tasks;

namespace AnointedAutomation.Repository.MySql
{

    /// <summary>
    /// Dynamic DbContext that can be used without predefined entity configurations.
    /// For production use, inherit from this class and add your DbSet properties.
    /// </summary>
    public class DynamicDbContext : DbContext
    {
        /// <summary>
        /// Constructor with options.
        /// </summary>
        public DynamicDbContext(DbContextOptions<DynamicDbContext> options) : base(options)
        {
        }

        /// <summary>
        /// Override to configure the model.
        /// </summary>
        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);
        }
    }
}
