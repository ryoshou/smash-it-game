# Firebase Unity SDK 14.1.0 (Analytics + Crashlytics)

Official tarballs from `https://dl.google.com/games/registry/unity/<package>/<package>-14.1.0.tgz`, referenced by
`Packages/manifest.json` as `file:` dependencies.

`com.google.firebase.app-14.1.0.tgz` is repacked with one change: its `package.json` no longer depends on
`com.google.external-dependency-manager`. The project already gets Unity's copy (`com.unity.external-dependency-manager`,
through Google Mobile Ads), which ships the same `Google.*` editor assemblies; both together would collide.

To update: download the new versions, repeat that one edit for `com.google.firebase.app`, update the manifest.
