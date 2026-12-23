import 'package:firebase_core/firebase_core.dart';

/// The Firebase project of this build, from `--dart-define-from-file`.
///
/// The values never live in the repository: each developer keeps them in
/// `Core.Mobile/firebase.local.json` (git-ignored, see `firebase.example.json`)
/// and runs `fvm flutter run --dart-define-from-file=firebase.local.json`.
/// A build without them has push turned off and makes no push request.
abstract final class PushConfig {
  static const _apiKey = String.fromEnvironment('FIREBASE_API_KEY');
  static const _appId = String.fromEnvironment('FIREBASE_APP_ID');
  static const _senderId = String.fromEnvironment('FIREBASE_SENDER_ID');
  static const _projectId = String.fromEnvironment('FIREBASE_PROJECT_ID');

  static bool get isConfigured =>
      _apiKey.isNotEmpty &&
      _appId.isNotEmpty &&
      _senderId.isNotEmpty &&
      _projectId.isNotEmpty;

  static FirebaseOptions get options => const FirebaseOptions(
    apiKey: _apiKey,
    appId: _appId,
    messagingSenderId: _senderId,
    projectId: _projectId,
  );
}
