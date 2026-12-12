[English](UIX-TEST14-FEEDBACK.md)｜[日本語](UIX-TEST14-FEEDBACK.ja.md)

# UIX test14: improvements since preview.10

This covers the "Reproduce a Figma UI template" task and `rloop-test14/artifacts/resoloop-test-notes.md`. The production environment was Resonite 2026.9.14.1239 / ResoniteLink 0.13.1.0 / resoloop 0.1.0-preview.10. What follows are source changes made afterwards; it is not a list of features included in the preview.10 distribution.

These improvements are packaged locally as 0.1.0-preview.11. Publishing to nuget.org is done separately.

## Findings and implementation

| Problem during production | Investigation / response |
| --- | --- |
| Slot names containing `/` or leading whitespace cannot be resolved by a stable selector | Replaced the logic that re-split names from a string path, and checkpoint schema 2 now stores an array of names. `path:["Root","A/B"," Label "]` allows exact specification. Tested reconnection, prune, and a different hierarchy with the same display path. |
| Same-name siblings with different keys could be created, but the next diff becomes ambiguous | Rejected with `APPLY_SIBLING_NAME_DUPLICATE` before the first change. Names are not changed automatically. |
| NullReferenceException when the asset kind is omitted | Returned during validation as `ASSET_KIND_MISSING`, and a null asset as `ASSET_INVALID`. Added a local texture declaration example to the skill. |
| After migrating from Slider to BooleanValueDriver, TargetField becomes empty | A minimal live test reproduced the reference being rejected while the old Slider's drive remains. After lifecycle changes, the symbolic reference is read back, repaired once, and re-verified. Any remaining mismatch is `APPLY_REFERENCE_NOT_RETAINED`. Deletion still happens only with an explicit `--prune --yes`, as before. |
| Changing the key of a radio background deletes even the new background on the first prune | Reproduced and fixed the case where a new key with the same name reuses the old Slot. A new Slot is now created for the new role, and corrupted state where live and stale keys point to the same ID is rejected with `APPLY_SLOT_OWNERSHIP_CONFLICT` before any change. Containment for deletion is decided by actual IDs and parent-child relationships, not by display paths. This does not claim to have reproduced every intermediate state of the original production. |
| Running audit and apply concurrently caused checkpoint updates to fail on Windows | Introduced a sharing mode in which readers allow replacement, replacement from a unique temporary file, and short read retries. Writers to the same state take an exclusive lock and are rejected with `APPLY_STATE_BUSY` before any change. Regression-tested with 4 readers and 100 replacements. |
| Quotation marks got mixed into raw reference values | `REFERENCE_VALUE_QUOTED` explains the difference between shell quoting and quotation marks in the value itself. |
| Image and Button problems are hard to track with audit alone | Added observation items to `uix audit` for texture/provider settings, sprite/material references, Button ColorDrivers, and editor/handle drives. These are not used to judge load completion or rendering success. |

To change a Slot key while keeping the same object, use `migrateFrom`. Replacing it with a new key is treated as a separate role. Existing checkpoint schema 1 can still be read and is migrated to schema 2 on the next save. Because old state has no name arrays, information about past ambiguous paths cannot be recovered. Do not take schema 2 state back to preview.10 and use it. The declaration JSON's `schemaVersion: "1"` is unchanged.

## The checkerboard pattern cannot be attributed to compression settings alone

In the original `forms-live.jpg` the image areas show a checkerboard pattern, and it is improved in `forms-uncompressed.jpg`. However, that change toggled `Uncompressed=true` and `CrunchCompressed=false` at the same time, so the effects of compression format, selection of derived data, and reloading could not be separated.

In the Resonite log from that time, `MENTAIKO - 2026.9.14.1239 - 2026-09-15 08_55_13.log`, line 4695 at 09:25:55.795 shows `Could not gather asset variant` for an import URL matching the original c4f8ac26...png. The variant was `compression=BC3_Crunched&quality=100&width=796&height=244`. This is evidence of a failure to fetch or load derived data, not evidence that the compressed pixels were corrupted. Network errors at other times and for other URLs are not mixed into the evidence for this image.

The same 3 original PNGs were imported into dedicated `ResoLoop_Test_TextureVariants_*`, and the saved providers and URLs were confirmed to match. For the same URLs, the following 4 conditions were compared, 12 images in total.

| Column | Uncompressed | CrunchCompressed |
| --- | --- | --- |
| 1 (default) | false | true |
| 2 | false | false |
| 3 | true | true |
| 4 | true | false |

In captures taken after waiting, all conditions displayed correctly. A reload under the default condition was also included in the test, and the original providers and the user's cache were not modified. It does not currently reproduce persistently, and whether the fetch failure at that time came from the server, the cache, or local generation cannot be determined. For that reason, the CLI and skill defaults have not been switched to Uncompressed across the board. Instead, a diagnostic procedure was left in place that gathers the source, URL, variant, and log at the time of failure and compares one item at a time.

The evidence is the local `artifacts/test14-textures/texture-observations.json`, `texture-settled.jpg`, `texture-default-retry.jpg`, and `texture-cleanup.json`. Personal full logs and assets are not brought into source control. Re-testing uses the opt-in `TextureVariantIntegrationTests`, with up to 3 file paths specified in `RESOLOOP_TEXTURE_SAMPLES`, separated by `;`.

## Production knowledge to keep in the skill

- Distinguish Figma's static states from working controls, and list the required behavior of input/caret, dropdown, radio, toggle, tabs, slider, and progress before production.
- Use the native caret of TextEditor/TextField, and check that a static caret from the design is not duplicated.
- Button may initialize Image ColorDrivers. Observe the alpha and target for Normal/Highlight/Press/Disabled, and decide who owns Tint.
- The default material reference of UIX.Text is also subject to the portable audit. Consider a shared UI_TextUnlitMaterial under the owning root and explicit Materials references, and check shader dependencies separately.
- Do not judge the front-to-back order of OutlinedArc and Text by hierarchy order alone. Try local material/render/depth settings, and do not spread changes to the whole shared material.
- For generic Components, use the exact assembly-qualified type name returned by Reflection. Report verified downstream field changes separately from actual clicks/input, multi-user, and save/reload.

Detailed working procedures are consolidated in [resonite-uix](../skills/codex/resonite-uix/SKILL.md). This change keeps the existing Layout knowledge and strengthens asset diagnostics, input, and reference ownership during migration.

## Verification scope

`dotnet build ResoLoop.slnx --no-restore` succeeded (0 warnings, 0 errors), and 235 offline tests passed. 10 opt-in live regression tests and 1 separately run texture comparison passed. The 3 changed skill entrypoints passed quick_validate. Because the integration harness succeeding in a normal solution test does not mean live tests ran, this live count includes only those run with an explicit connection.

Offline, the following were verified: asset validation, same-name siblings, name arrays, old state migration, key replacement, reference reconnection, prune safety, concurrent checkpoint reads/writes, and audit observation items. Live, the following were confirmed: Slider drive target conflicts, both ends of BooleanValueDriver connected after an explicit prune, replacement of a same-name background, re-resolution from a separate connection, and re-apply with no changes. The dedicated roots for the image comparison and driver tests were deleted in finally after matching names and IDs.

Actual user input, multi-user sync, and save/reload of the original library were outside the scope of this test. The original production work was not edited.
