# Changelog

All notable changes to this package will be documented in this file.

The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.1.0/),
and this project adheres to [Semantic Versioning](https://semver.org/spec/v2.0.0.html).

## [1.0.0] - 2026-12-16

### Added

- Initial release of the Conscience CLI.
- `check` command: read an action from stdin, write verdict JSON to stdout.
- `claude-hook` command: read a Claude Code PreToolUse call from stdin; exit 2 on block.
- `mcp` command: run the conscience_check MCP tool over stdio JSON-RPC 2.0.
- `serve` command: run the HTTP endpoint `POST /conscience/check`.
- JSON Lines judgment store for persisting verdicts across runs.
- Configuration binding with required fields for Owner, Provider, StorePath, and HookTools.
- Model-agnostic judging: the conscience config specifies the provider (Anthropic, OpenAI, or Gemini) and the agent being judged is never the one grading itself.
