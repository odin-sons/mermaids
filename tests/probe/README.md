# Settings probe

Run only on a disposable Valheim dedicated server. The probe temporarily changes provider state in the server process, writes test settings and quits. Keep it out of player profiles and release packages.

1. Build Mermaids and Probe with the same game and BepInEx references. Install both DLLs and the shared ValheimModding YamlDotNet package.
2. Set `Lock Configuration = true` in `[General]` and `Song - Enabled = false` in `[Siren]` in `BepInEx/config/Odin_Sons.Mermaids.cfg`.
3. Set the process environment variable `MERMAIDS_PROBE_PROVIDER` for one run per row. Restart the process between runs.

| Expected provider | CCS |
| --- | --- |
| ServerSync | Absent |
| ConditionalConfigSync | 1.0.10 or 1.0.11, tested separately |

Look for `Mermaids version exchange passed` and `Settings probe passed for <provider>`. Negative cases deliberately log provider mismatches and invalid snapshots. A successful process exit alone does not prove that the probe passed. Without the variable the probe runs the broader gameplay checks instead.

The probe uses paired in-memory ZRpc sockets and each provider's serializer. Check the Unity log for the following results.

- Both providers reject missing snapshots and full snapshots missing the song setting. ServerSync also rejects a truncated packet and a partial update before the first full snapshot.
- A locked client cannot change the active song setting. Saving and reloading preserves the server override during the session and the local value on disk after logout.
- ServerSync repeats the file check with an unlocked server and with an administrator exemption on a locked server. The final ordinary client must be locked again.

Reflection targets the tested provider versions. Repeat with real players to verify transport, administrator identity, the configuration UI, reconnects and the return to solo play.

## Switching providers in one process

Set `MERMAIDS_PROBE_SNAPSHOT` to an absolute temporary file path shared between the runs. First run the ServerSync scenario with `Song - Radius = 23` to export a full packet. Then run the ConditionalConfigSync scenario with `Song - Radius = 18`. Keep the audio at its default volume. The second process simulates four connections alternating between ServerSync and CCS, starting with ServerSync. It checks the early snapshot, permission to edit, local audio, reload and restoration of the solo radius (11 m). Look for four `Provider switch passed` lines in the Unity log.

For a separate live check, run two private servers with those radii and a client with CCS, a local radius of 11 m, song enabled and a distinct volume. Join SS, CCS and SS again without restarting. Verify the radius and lock in each world and the original local values after each logout.
