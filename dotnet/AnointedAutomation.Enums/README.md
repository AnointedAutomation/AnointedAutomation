# AnointedAutomation.Enums

Jesus is King ✝️

Shared enums for the AnointedAutomation ecosystem. Types are intentionally small, stable and dependency-free.

## Enums

| Enum | Purpose |
|---|---|
| `CardType` | Payment card brand. |
| `ModerationCategory` | Content moderation category. |
| `PaymentMode` | Test or live mode for payment provider credentials and requests. |
| `PaymentOperation` | Payment operation kind. |
| `PaymentProvider` | Payment gateway provider. |
| `PaymentType` | Payment type. |
| `SortDirection` | Ascending/descending for keyset pagination. |
| `SubscriptionStatus` | Subscription lifecycle state. |
| `TransactionStatus` | Transaction lifecycle state. |
| `WebhookEventType` | Payment/webhook event type. |

## Notes

- Value `0` means `None`/`Unknown` ("not determined") unless the type is a deliberate exception documented in `CONTRIBUTING.md`.
- New values are additive (minor version bump).

## License

MIT. See [LICENSE](../../LICENSE).
