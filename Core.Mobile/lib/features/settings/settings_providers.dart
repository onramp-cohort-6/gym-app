import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:gymhive/app/active_gym_provider.dart';
import 'package:gymhive/app/push/push_registration.dart';
import 'package:gymhive/app/session_provider.dart';
import 'package:gymhive/features/settings/settings_models.dart';
import 'package:gymhive/features/settings/settings_repository.dart';
import 'package:gymhive/infrastructure/api/account_api.dart';
import 'package:gymhive/infrastructure/api/auth_api.dart';

final settingsRepositoryProvider = Provider<SettingsRepository>(
  (ref) => RealSettingsRepository(ref.watch(accountApiProvider)),
);

final accountProvider = FutureProvider.autoDispose<AccountInfo>(
  (ref) => ref.watch(settingsRepositoryProvider).account(),
);

final sessionsProvider = FutureProvider.autoDispose<List<SessionInfo>>(
  (ref) => ref.watch(settingsRepositoryProvider).sessions(),
);

/// True when the other device was signed out. The list is read again.
Future<bool> revokeSession(WidgetRef ref, String sessionId) async {
  try {
    await ref.read(settingsRepositoryProvider).revokeSession(sessionId);
    return true;
  } on Object {
    return false;
  } finally {
    ref.invalidate(sessionsProvider);
  }
}

enum PasswordStatus {
  idle,
  saving,
  saved,
  wrongCurrent,
  refused,
  offline,
  failure,
}

final changePasswordProvider =
    NotifierProvider.autoDispose<ChangePasswordNotifier, PasswordStatus>(
      ChangePasswordNotifier.new,
    );

class ChangePasswordNotifier extends Notifier<PasswordStatus> {
  /// The server's password rules the last new password broke.
  Set<PasswordRule> brokenRules = const {};

  @override
  PasswordStatus build() => PasswordStatus.idle;

  Future<void> change(String current, String next) async {
    if (state == PasswordStatus.saving) return;
    state = PasswordStatus.saving;
    try {
      await ref
          .read(settingsRepositoryProvider)
          .changePassword(currentPassword: current, newPassword: next);
      state = PasswordStatus.saved;
    } on PasswordException catch (error) {
      brokenRules = error.rules;
      state = switch (error.failure) {
        PasswordFailure.wrongCurrent => PasswordStatus.wrongCurrent,
        PasswordFailure.refused => PasswordStatus.refused,
        PasswordFailure.offline => PasswordStatus.offline,
        PasswordFailure.unknown => PasswordStatus.failure,
      };
    } on Object {
      state = PasswordStatus.failure;
    }
  }
}

/// Signs the member out on this device. The router then shows the welcome page.
/// This phone leaves the push devices first, while the API still accepts the
/// member.
Future<void> signOut(WidgetRef ref) async {
  await ref.read(pushRegistrationProvider).unregister();
  await ref.read(sessionApiProvider).signOut();
  ref.read(activeGymIdProvider.notifier).set(null);
  ref.read(sessionProvider.notifier).set(SessionState.signedOut);
}
