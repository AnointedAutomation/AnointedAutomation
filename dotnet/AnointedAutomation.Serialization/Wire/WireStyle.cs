// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

namespace AnointedAutomation.Serialization.Wire
{
    /// <summary>The key style an outside (vendor) API writes its JSON keys in.</summary>
    public enum WireStyle
    {
        /// <summary>camelCase ("orderId").</summary>
        Camel = 0,

        /// <summary>PascalCase ("OrderId").</summary>
        Pascal = 1,

        /// <summary>snake_case ("order_id").</summary>
        Snake = 2,

        /// <summary>SCREAMING_SNAKE_CASE ("ORDER_ID").</summary>
        ScreamingSnake = 3,

        /// <summary>kebab-case ("order-id").</summary>
        Kebab = 4,

        /// <summary>dotted.case ("order.id").</summary>
        Dotted = 5,
    }
}
