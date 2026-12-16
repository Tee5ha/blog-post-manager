# 7. AI writing suggestions with a rule-based fallback

## Context

The editor offers title, excerpt and tag suggestions. An LLM gives better suggestions, but it needs an API key, costs money, adds latency and can fail or refuse.

## Decision

- `IContentAssistant` has two implementations:
  - `HeuristicContentAssistant` is the default. It uses headings, word frequency and the opening paragraph, with no network calls.
  - `LlmContentAssistant` calls the Anthropic Messages API with structured JSON output. It is enabled only when `AI__Provider=anthropic` and `AI__ApiKey` are set.
- The LLM call runs behind a resilience pipeline with a 10-second budget. Any failure falls back to the rule-based result: a timeout, an error status, malformed JSON, a refusal or truncated output.
- The post's text is sent inside delimiters, and the system prompt tells the model to ignore instructions inside them. The output is clamped to the domain's rules (title length, tag format, at most five tags) before it reaches the client.
- Every response reports its source (`llm` or `heuristic`), and the UI labels suggestions accordingly. Suggestions are never applied automatically.

## Consequences

- The feature works with no configuration and keeps working when the provider is down.
- Prompt injection inside a post can at worst produce odd suggestions that the author sees and ignores.
- The assist endpoint has its own rate limit, because each call can cost money.
