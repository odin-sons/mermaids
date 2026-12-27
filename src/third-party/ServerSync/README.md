# ServerSync

Source and license from [blaxxun-boop/ServerSync at c57c2aa](https://github.com/blaxxun-boop/ServerSync/tree/c57c2aa54e07cdcc7630d6068699ea781622323e).

Mermaids compiles ConfigSync.cs directly. Top-level types are internal, nullable annotations are enabled in the file, and JetBrains annotations are omitted.

[ConnectionPatches](../../Patches/ConnectionPatches.cs) replaces the upstream client RPC registration. It buffers ServerSync messages until PeerInfo, when optional CCS has released ownership. Both client configurations use [ClientSession](../../Configuration/ServerSyncClient.cs) to apply a complete initial snapshot, enforce locks and restore local settings.

- A standard installation reuses the entries registered by the normal ServerSync constructor. The session handles client edits so the original change callback does not broadcast them twice.
- A CCS installation loads only the ServerSync persistence patches. When joining a ServerSync host, temporary entries use the same packet reader without starting another version check or changing persistent config tags.

Saving during the session serializes the original local values, including for administrators and unlocked servers. Shutdown or a new connection clears the session and any pending fragments.

When no previous version handler exists, the client forwards unmatched version announcements to Mermaids. The CCS failure panel can display sanitized IDs and nonzero minimum versions. ServerSync does not transmit the required flag, so these are diagnostic hints. They do not affect admission.
