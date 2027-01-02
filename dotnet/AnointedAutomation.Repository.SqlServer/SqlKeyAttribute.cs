// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;


namespace AnointedAutomation.Repository.SqlServer
{

    /// <summary>
    /// Marks a property as part of the table's primary key. When none are marked, a property named
    /// <c>Id</c> (case-insensitive) is used as the single-column key.
    /// </summary>
    [AttributeUsage(AttributeTargets.Property, AllowMultiple = false, Inherited = true)]
    public sealed class SqlKeyAttribute : Attribute { }

}
