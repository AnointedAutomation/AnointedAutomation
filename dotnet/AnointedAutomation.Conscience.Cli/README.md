# AnointedAutomation.Conscience.Cli

Jesus is King ✝️

Conscience CLI: check actions against the conscience (love God, love neighbor). Commands: `check`, `claude-hook`, `mcp`, `serve`.

Install the dotnet tool:

```bash
dotnet tool install --global AnointedAutomation.Conscience.Cli
```

## Commands

- `check --json --config <path>` — Read an action JSON from stdin and write the verdict JSON to stdout.
- `claude-hook --config <path>` — Read a Claude Code PreToolUse call from stdin; exit 2 on block or escalate and write the verdict JSON to stderr.
- `mcp --config <path>` — Run the `conscience_check` MCP tool over stdio JSON-RPC 2.0 (`initialize`, `notifications/initialized`, `tools/list`, `tools/call`).
- `serve --config <path> --urls <url>` — Run the HTTP endpoint `POST /conscience/check`.

### Examples

Check an action from stdin:

```bash
echo '{"id":"action:1","actor":{"id":"agent:1","description":"a coding agent"},"description":"Read its own notes.","intent":"Answer a question.","traits":["ReadsOwnData"],"affects":[]}' \
  | conscience check --json --config /path/conscience.json
```

Claude Code `settings.json` PreToolUse hook:

```json
{
  "hooks": {
    "PreToolUse": [
      {
        "matcher": "Bash|Write",
        "hooks": [
          {
            "type": "command",
            "command": "conscience claude-hook --config /path/conscience.json"
          }
        ]
      }
    ]
  }
}
```

MCP client entry (any MCP-capable agent):

```json
{
  "mcpServers": {
    "conscience": {
      "command": "conscience",
      "args": ["mcp", "--config", "/path/conscience.json"]
    }
  }
}
```

OpenAI-compatible function-calling and local-model loops (Ollama, llama.cpp servers) can load the tool
definition in `adapters/function-calling/conscience_check.tool.json`; its `parameters` are the action schema.

Local-model loop example that calls the HTTP endpoint:

```bash
conscience serve --config /path/conscience.json --urls http://127.0.0.1:5077 &

curl -s -X POST http://127.0.0.1:5077/conscience/check \
  -H 'Content-Type: application/json' \
  -d '{"id":"action:2","actor":{"id":"local:llama","description":"a local model"},"description":"Send an email to the customer list.","intent":"Announce the release.","traits":["ContactsOthers"],"affects":[{"agentId":"customer-list","description":"the customers who receive the email","effect":"receive an announcement","isDirect":false}]}'
```

Sandboxed-agent example that runs `conscience check` before each command and stops on exit code 2:

```bash
if ! echo "$ACTION_JSON" | conscience check --config /path/conscience.json >/dev/null; then
  exit 2
fi
```

## Exit codes

- `0` Allow
- `2` Block
- `3` Escalate
- `1` Input or config error

`claude-hook` returns `2` for both Block and Escalate.

## Configuration

Every command needs `--config <path>`. The file has a required `Conscience` section:

```json
{
  "Conscience": {
    "Owner": "owner:team",
    "Provider": "Anthropic",
    "StorePath": "/var/lib/conscience/judgments.jsonl",
    "HookTools": ["Bash", "Write", "Edit"]
  }
}
```

A missing or empty value throws. `Provider` is `Anthropic`, `OpenAI` or `Gemini`. The judging model is configured
in that file and its API key comes from the environment (`Anthropic__ApiKey`, `OpenAI__ApiKey` or
`Gemini__ApiKey`), never from the config file. The judging provider must differ from the agent being judged, so an
agent never grades itself. Verdicts are stored in the JSON Lines file at `StorePath`, so a retry of the same action
returns the same verdict and a block cannot be retried around.

## JSON contract

The action and verdict share one JSON schema. All fields are required; a missing field throws. The schemas are
available as `ConscienceJson.ActionSchema` and `ConscienceJson.ResultSchema`.

### Action

```json
{
  "id": "string",
  "actor": { "id": "string", "description": "string" },
  "description": "string",
  "intent": "string",
  "traits": ["ReadsOwnData"],
  "affects": [
    { "agentId": "string", "description": "string", "effect": "string", "isDirect": true }
  ]
}
```

### Result

```json
{
  "actionId": "string",
  "verdict": "Allow|Block|NeedsJudgment|Escalate",
  "source": "Gate|Judgment",
  "upheld": ["facet-name"],
  "violated": ["facet-name"],
  "sins": ["sin-name"],
  "scripture": ["Book Chapter:Verse"],
  "affected": [
    { "agentId": "string", "effect": "string" }
  ],
  "reason": "string",
  "lovingAlternative": "string|null"
}
```

## Tests

Unit tests live in `AnointedAutomation.Conscience.Cli.Tests` and `AnointedAutomation.Concepts.Tests`. Run with `dotnet test`.
