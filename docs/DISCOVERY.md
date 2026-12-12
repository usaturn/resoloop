[English](DISCOVERY.md)｜[日本語](DISCOVERY.ja.md)

# ResoniteLink session discovery

Available in the NuGet distribution as of preview.13. The adapter uses `LinkSessionListener`, which is included in the official `YellowDogMan.ResoniteLink` 0.13.1, and receives the same session announcements as the UnitySDK. No dependency version updates or port brute-forcing are required.

```powershell
resoloop discover --json
resoloop status --url auto --json
resoloop status --url auto --session 'orange World' --json
resoloop status --url auto --session 'S-...' --discovery-seconds 20 --json
```

`discover` listens on UDP 12512 for 12 seconds by default and returns `durationSeconds`, `count`, and `sessions`. Each candidate has `sessionId`, `sessionName`, `url`, and `lastSeenUtc`. The wait time is set with `--discovery-seconds`, from 1 to 60 seconds. The official announcement interval is 10 seconds, so 0 results from a short wait does not necessarily mean nothing is running. It returns the candidates present when the time expires and does not decide the target from the first announcement alone. Close announcements, updates, and expiry follow the official listener, and the adapter also excludes invalid ports and stale announcements.

`--url auto` works with any command that uses an existing WebSocket connection (status, doctor, inspect, apply, live capture, Flux deploy, etc.). It selects a unique result from discovery before connecting, and uses that URL from then on. `--session` is a case-sensitive exact match against the ID or the name, and is combined with `--url auto`. If several candidates share the same name, choose by ID. Discovery alone does not verify connectivity or world contents, so actual connection and target checks are still required.

It can also be enabled with the environment variable `RESONITE_LINK_URL=auto` or `"resoniteLinkUrl": "auto"` in config. The existing CLI > environment > project > user precedence is kept, and a failure of a normal URL setting does not switch to another session. Discovery results are not automatically saved to config. When no URL is set, discovery can be chosen from the error guidance.

An AI using the bundled skill runs `discover` by itself before asking the user for a port when no valid target is configured. If there is 1 result, it connects without further confirmation; if there are several, it prefers a session the user has already chosen, and if none has been chosen, it shows the names and URLs and asks the user to choose. If there are 0 results, it retries once with a 20-second wait, and if still nothing is found, it asks the user to enable ResoniteLink or provide the URL. The selected URL is passed explicitly to subsequent commands, to avoid rediscovering each time and switching targets. This is the AI's working procedure, not a change to the spec that makes the CLI itself connect automatically when no URL is specified.

| State | Result |
| --- | --- |
| `discover` finds 0 | Success, empty list. Check the wait time and whether ResoniteLink is enabled |
| auto finds 0 / nothing matches the selector | `RESONITE_DISCOVERY_NOT_FOUND` |
| auto matches multiple | `RESONITE_DISCOVERY_AMBIGUOUS`, with the candidate list |
| Cannot listen on UDP | `RESONITE_DISCOVERY_UNAVAILABLE` |
| Normal URL combined with `--session` | `DISCOVERY_SELECTOR_REQUIRES_AUTO` |
| Ctrl+C / command deadline | Disposes the listener and returns the existing `CANCELLED` / `COMMAND_TIMEOUT` |

Even for announcements coming from this PC's LAN address, the connection URL is `localhost`. On a real machine, a WebSocket connection to the LAN address returned HTTP 400, and connecting with localhost, as the UnitySDK does, succeeded. For announcements from another PC, the sender address is combined with `linkPort` in the announcement (the UDP source port is not reused). Use across a LAN requires the announcement to arrive and the connection to be permitted; remote connections have not been verified on real machines.

The discovery `sessionId` is the world session ID included in the announcement. `connectionId` in `status` is per-WebSocket-connection diagnostic information. After reloading a world, rediscover, and do not manually reuse earlier Slot or Component raw IDs.

When applying generated content, if a world session ID that uniquely corresponds to the target URL can be obtained, apply saves it in the checkpoint's `worldSessionId`. If both the previous and current IDs match, the saved IDs are checked against the current Slots and Components even after restarting the CLI. If the ID is missing in an old checkpoint, if UDP is unavailable, or if no announcement uniquely corresponding to the target is found, matching uses the saved paths and the evidence of managed Components. See [Declarative apply and checkpoints](DECLARATIVE.md).

Implementation basis:

- [Official LinkSessionListener (pinned commit for 0.13.1)](https://github.com/Yellow-Dog-Man/ResoniteLink/blob/067afad3d1977b3806cbad077f4e8a534f56f451/ResoniteLink/LinkSessionListener.cs)
- [Official announcement model](https://github.com/Yellow-Dog-Man/ResoniteLink/blob/067afad3d1977b3806cbad077f4e8a534f56f451/ResoniteLink/Models/ResoniteLinkSession.cs)
- AutoDiscovery and ConnectPressed in the user-specified UnitySDK `Assets/ResoniteSDK/Editor/Managers/ResoniteLinkWindow.cs`. Referenced only; the SDK was not modified.

The live regression test is opt-in with `RESOLOOP_RUN_INTEGRATION=1`. If there are multiple sessions, specify the ID or name explicitly with `RESOLOOP_DISCOVERY_SESSION` and run `SessionDiscoveryIntegrationTests`. It only receives announcements and retrieves session information, and does not modify the world.

Real-machine check on 2026-09-19: discovered "orange World" on Resonite 2026.9.18.82 / ResoniteLink 0.13.1.0, and connected successfully to `ws://localhost:64696/` without specifying a port manually. After discovery was interrupted by a command deadline, a new discovery and connection also succeeded.
