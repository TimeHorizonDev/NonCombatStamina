# Changelog

## 1.0.2

- Rebuilt with ServerSync compiled from the v1.20 source, so a Linux dedicated server no longer hits a Harmony "Illegal byte sequence" or missing custom-attribute error when patches are rebuilt on shutdown.
- README now includes a More mods by TimeHorizon section.
- Store packages are now separate Hexium and Thunderstore zips. Each package's More mods section links only to that store, and GitHub links are omitted from the package.
- Documentation and packaging fixes. No gameplay changes.

## 1.0.1

- Confirmed compatible with Valheim 1.0.30. All stamina and combat patch targets still match.
- Improved: stamina patches now swap the game's `UseStamina` call for a small helper instead of inserting branch logic around it, which is safer across game updates. If a call can't be found, that method stays vanilla and a `Compatibility:` warning is logged.

## 1.0.0

- Initial version.
