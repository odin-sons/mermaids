---
name: mermaids-integration
description: Evaluate a Valheim mod API, optional dependency or synchronization provider for Mermaids. Use for source comparisons, load order, handshake design and deciding whether to reuse, adapt or bundle a library.
---

# Evaluate a Mermaids integration

1. State the observable requirement and who controls it. Check whether existing configuration or a supported API already solves it. For spawn or loot changes, check the relevant external mod's existing selectors before adding Mermaids settings.
2. Identify the installed package version, upstream revision and the copy actually built. Check project references, packaging and required versus soft dependencies. When comparing another mod's fork, diff both against upstream and isolate behavior changes from formatting.
3. Trace the relevant entry points in source or assembly metadata. Record what the public API exposes, what requires private access and when callbacks run. Check initialization with the optional assembly absent. Keep optional types out of unconditional loading paths.
4. Compare feasible options by player installation steps, compatibility, maintenance and failure behavior. Prefer a small adapter when it covers the contract. For embedded code, preserve license and provenance, isolate local changes and explain why they are needed.
5. For uncertain behavior, reproduce the smallest case before changing production code. State what evidence would rule out the proposed approach.

## Compare established Valheim patterns

For a new design or an unfamiliar game hook, look for a maintained, widely used mod by an established Valheim author solving the same problem. Start with the relevant upstream implementation, such as [blaxxun-boop's LocalizationManager](https://github.com/blaxxun-boop/LocalizationManager) for localization. Reuse an existing comparison if the assumptions still hold.

Inspect the actual call sites and lifecycle. Record the source revision, the useful idea, its assumptions and what Mermaids should adapt or reject. Verify it against the target game and BepInEx versions. Popularity alone does not establish compatibility. Prefer adopting the approach over importing code. Check licensing and attribution before reusing source.

## When the integration affects multiplayer

- Map host and client independently, including absence on either side, both absent, both present and unsupported versions. Separate the base mod's version gate from provider requirements. Check which side rejects the connection and what the player sees.
- Trace registration, handshake, first snapshot, permissions, updates and shutdown in order. A server may send values before the client finishes choosing a provider. Check for lost packets, duplicate handlers and stale ownership.
- Verify that exactly one mechanism controls each shared entry. Distinguish an intentionally local setting from a required snapshot that failed to arrive. Check that the player cannot override a server lock.
- Hand the expected outcomes to the runtime checks in [mermaids-playtest](../mermaids-playtest/SKILL.md). Label source predictions separately from observed results.
