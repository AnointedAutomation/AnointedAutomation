# Third-party transfer register

This register covers outbound paths in the library source. A host match in a test
does not establish that a deployment sends personal data. No deployment, recipient
region, signed agreement or transfer mechanism has been verified here.

| Recipient and endpoint | When data leaves the host | Data and decision |
| --- | --- | --- |
| AWS CloudFront range publication at `ip-ranges.amazonaws.com/ip-ranges.json` | The shipped IP preset compares addresses locally. Refreshing the public list contacts AWS. | The downloader exposes its network address and request metadata. The lookup does not send visitor addresses. Assess the refresh host separately if it identifies an individual. |
| Google Gemini at `generativelanguage.googleapis.com` | A caller invokes the configured Gemini adapter. | Google receives the prompt, system instruction, model options and authenticated request metadata. Personal data clearance remains open for each deployment. |
| OpenAI at `api.openai.com/v1/chat/completions` | A caller invokes the configured OpenAI adapter. | OpenAI receives the prompt, message instructions, response format and authenticated request metadata. Personal data clearance remains open for each deployment. |

## Before sending personal data

The deploying controller must identify the actual endpoint, contracting entity,
processing and support locations, subprocessors, retention period and deletion
procedure. Record the purpose, lawful basis, minimization steps and processor terms.
Remove identifiers and secrets from prompts wherever possible.

For each restricted international transfer, attach the applicable adequacy decision
and scope or the executed standard contractual clauses, transfer impact assessment
and supplementary safeguards. Record the approver, date and review trigger. If no
restricted transfer occurs, document why. Keep personal data out of these integrations
until that assessment is complete. Repeat it when the endpoint, provider terms or
data categories change. The library does not enforce this deployment decision.

## Source evidence

- `dotnet/AnointedAutomation.APIMiddlewares/Security/IpProviderPresets.Data.cs` contains the shipped ranges.
- `dotnet/AnointedAutomation.Concepts.Gemini/GeminiLanguageModel.cs` builds Gemini requests.
- `dotnet/AnointedAutomation.Concepts.OpenAI/OpenAILanguageModel.cs` builds chat requests.

The corresponding adapter tests inspect intercepted requests. Neither those tests
nor a passing endpoint-coverage check establish legal clearance.
