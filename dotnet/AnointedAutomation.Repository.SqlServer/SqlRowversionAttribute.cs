// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;


namespace AnointedAutomation.Repository.SqlServer
{

    /// <summary>
    /// Marks a <c>byte[]</c> property as the rowversion/timestamp optimistic-concurrency column.
    /// </summary>
    [AttributeUsage(AttributeTargets.Property, AllowMultiple = false, Inherited = true)]
    public sealed class SqlRowversionAttribute : Attribute { }

}
