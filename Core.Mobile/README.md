# GYMHIVE mobile app

The Flutter app for gym members. Today it has the app setup: five tabs with placeholder screens, English and Arabic.
It does not call the API yet. The rules for writing features are in [CLAUDE.md](CLAUDE.md).

## Set up

You need the Android SDK with an emulator or a phone, and JDK 17 or newer.

1. Install [fvm](https://fvm.app/documentation/getting-started/installation), which manages the Flutter version.
2. In this folder, install the version pinned in `.fvmrc`:

   ```bash
   fvm install
   ```

3. Accept the Android licenses once:

   ```bash
   fvm flutter doctor --android-licenses
   ```

4. Install the packages:

   ```bash
   fvm flutter pub get
   ```

The editor reports missing `app_localizations.dart` until step 4 has run.

## Run

Start an emulator, then:

```bash
fvm flutter run
```

The widgets button in the top bar of a placeholder screen opens the UI kit gallery (debug builds only). The translate
button in the top bar of a placeholder screen switches between English and Arabic. The choice is not
saved yet.

## Check before a pull request

```bash
fvm dart format --output=none --set-exit-if-changed .
fvm flutter analyze
fvm flutter test
fvm flutter build apk --debug
```

## Decisions

| Topic | Choice |
|---|---|
| Flutter | 3.50.2, pinned in `.fvmrc` |
| Application ID | `com.gymhive.app` |
| Platform | Android. iOS is not set up |
| State | Riverpod, without code generation |
| Navigation | go_router, `StatefulShellRoute` for the tabs |
| Languages | English and Arabic, `flutter gen-l10n` |
| Theme | Dark only. Values follow `docs/design/tokens.json` |
