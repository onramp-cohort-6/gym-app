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

## API client

The app calls the API through a Dart client generated from the API's OpenAPI document (S0.3).

| Path | What | Edit by hand? |
|---|---|---|
| `openapi/v1.json` | Snapshot of the API's `/openapi/v1.json` | No: the script writes it |
| `lib/infrastructure/api/generated/` | Generated client and models: `gym/` for the gym modules M1 to M11, `platform/` for the starter routes the app uses (`swagger_parser.yaml` lists them) | No: deleted and written again on every run |
| `lib/infrastructure/api/core/` | Dio setup, errors, dates, paging, idempotency keys | Yes |
| `lib/infrastructure/api/<domain>_api.dart` | One file per domain with its Riverpod provider. Features use only these | Yes |

### Live events

`lib/infrastructure/api/realtime_api.dart` keeps one SignalR connection while the member is signed in to a gym and the
app is on screen. A screen listens to `realtimeClientProvider`'s `events` and reads the change through the API: an event
is only a hint. `refresh` means events may have been missed. It comes after a reconnect, and every 30 seconds while
there is no connection.

### Regenerate

```bash
tool/generate_api.sh                                                # from the committed snapshot
tool/generate_api.sh --from http://localhost:5121/openapi/v1.json   # take a new snapshot from a running API first
```

On Windows, `tool/generate_api.ps1` takes the same arguments. Commit the snapshot and the generated folder together, in
a commit of their own (`chore(mobile): regenerate the API client`). The pull request size check skips both.

### Use a local API

Start the API with the `http` profile, so it listens on port 5121 without redirecting to https:

```bash
dotnet run --project Core.Api --launch-profile http   # from the repository root
```

- **Emulator:** `fvm flutter run`. The default `API_BASE_URL` is `http://10.0.2.2:5121`, which is the computer
  running the emulator.
- **Phone on USB:** forward the port, then point the app at it:

  ```bash
  adb reverse tcp:5121 tcp:5121
  fvm flutter run --dart-define=API_BASE_URL=http://localhost:5121
  ```

- **Another server:** `--dart-define=API_BASE_URL=https://...`, the origin only, without `/api/v1`.

On Android, plain http works only in debug builds and only to `10.0.2.2` and `localhost`
(`android/app/src/debug/res/xml/network_security_config.xml`).

### Build for stage

Build with the stage API's HTTPS origin and `APP_ENV=stage`. The version name then ends in `-stage`, so the APK is not
mistaken for the demo build. It has the same application ID, so installing it replaces the demo app on that phone.

```bash
fvm flutter build apk --release \
  --dart-define=API_BASE_URL=https://<stage host> --dart-define=APP_ENV=stage
```

### Run on an iPhone

You need a Mac with Xcode, CocoaPods and fvm. A free Apple ID is enough.

1. Connect the iPhone by cable, trust the Mac, and put both on the same Wi-Fi. Turn on Developer Mode on the phone
   (Settings > Privacy & Security) if iOS asks.
2. `open ios/Runner.xcworkspace`, add your Apple ID in Xcode > Settings > Accounts, then under the Runner target >
   Signing & Capabilities pick your team. A free team needs its own bundle ID, for example `com.gymhive.app.dev1234`.
   Do not commit your team or bundle ID.
3. Start the API on all interfaces, without a launch profile (the `http` profile listens on localhost only). The
   database must be running and migrated; `ConnectionStrings__CoreDb` is the one in `run-starter.sh`:

   ```bash
   # from the repository root
   ASPNETCORE_ENVIRONMENT=Development ConnectionStrings__CoreDb="..." \
   dotnet run --project Core.Api --no-launch-profile --urls http://0.0.0.0:5121
   ```

4. Run the app with the Mac's address (`ipconfig getifaddr en0`):

   ```bash
   fvm flutter devices
   fvm flutter run --profile -d <iphone-id> --dart-define=API_BASE_URL=http://<mac-ip>:5121
   ```

   Profile mode also lets the app open from the home screen. On "Untrusted Developer", trust your Apple ID under
   Settings > General > VPN & Device Management. With a free Apple ID the app stops opening after 7 days.

### Use it in a feature

A repository reads an API provider, for example `ref.watch(shopApiProvider)`, and maps the DTOs to the feature's own
models. Each API file re-exports only the types it uses.

- Every method throws `ApiException` (`kind`, `status`, `code`, `message`, `fieldErrors`). `isNotBuilt` is true for
  a contract route the server has not built yet (501 `Stub.Disabled`).
- Timestamps arrive as `ddMMyyyy HH:mm:ss` UTC strings; the API files add getters that return a UTC `DateTime`, such
  as `reservedAtUtc`. Gym-local dates and times are `GymDate` and `GymTime`, never a `DateTime`.
- An enum value the app does not know yet arrives as an `...Unknown` case instead of failing.

## Decisions

| Topic | Choice |
|---|---|
| Flutter | 3.50.2, pinned in `.fvmrc` |
| Application ID | `com.gymhive.app` |
| Release signing | `~/secrets/gymhive/key.properties` (or `GYMHIVE_SIGNING_PROPERTIES`); without it the release APK is unsigned |
| Platform | Android first. iOS runs from Xcode with a personal team; no iOS release build or CI |
| State | Riverpod, without code generation |
| API client | Generated by swagger_parser (dio, json_serializable) from `openapi/v1.json`. Only the client is generated; providers stay hand-written |
| Navigation | go_router, `StatefulShellRoute` for the tabs |
| Languages | English and Arabic, `flutter gen-l10n` |
| Theme | Dark only. Values follow `docs/design/tokens.json` |
