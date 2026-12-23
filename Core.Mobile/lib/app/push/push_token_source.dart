import 'dart:async';

import 'package:firebase_core/firebase_core.dart';
import 'package:firebase_messaging/firebase_messaging.dart';
import 'package:gymhive/app/push/push_config.dart';

/// Where this phone's push token comes from.
abstract interface class PushTokenSource {
  /// Asks the member to allow notifications. False when they refuse.
  Future<bool> requestPermission();

  /// This phone's token, or null when there is none.
  Future<String?> token();

  /// A new token, when the provider replaces the old one.
  Stream<String> get onTokenRefresh;

  /// Forgets the token on this phone.
  Future<void> deleteToken();
}

/// Used when the build has no Firebase project: no token, no prompt.
class DisabledPushTokenSource implements PushTokenSource {
  const DisabledPushTokenSource();

  @override
  Future<bool> requestPermission() async => false;

  @override
  Future<String?> token() async => null;

  @override
  Stream<String> get onTokenRefresh => const Stream.empty();

  @override
  Future<void> deleteToken() async {}
}

/// Firebase Cloud Messaging. Starts Firebase on first use.
///
/// It uses the FCM registration token on purpose: the API's push sender
/// (`FirebasePushSender`) sends to that token. The newer `register()` API gives
/// an installation id instead, which the API cannot send to, and turning it on
/// switches the token API off. Move only when the API moves.
// ignore_for_file: deprecated_member_use
class FirebasePushTokenSource implements PushTokenSource {
  Future<FirebaseMessaging>? _messaging;

  Future<FirebaseMessaging> get _ready => _messaging ??= () async {
    if (Firebase.apps.isEmpty) {
      await Firebase.initializeApp(options: PushConfig.options);
    }
    return FirebaseMessaging.instance;
  }();

  @override
  Future<bool> requestPermission() async {
    final settings = await (await _ready).requestPermission();
    return settings.authorizationStatus == AuthorizationStatus.authorized ||
        settings.authorizationStatus == AuthorizationStatus.provisional;
  }

  @override
  Future<String?> token() async => (await _ready).getToken();

  @override
  Stream<String> get onTokenRefresh =>
      Stream.fromFuture(_ready).asyncExpand((m) => m.onTokenRefresh);

  @override
  Future<void> deleteToken() async => (await _ready).deleteToken();
}
