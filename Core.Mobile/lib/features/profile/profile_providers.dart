import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:gymhive/app/active_gym_provider.dart';
import 'package:gymhive/app/preferences_revision_provider.dart';
import 'package:gymhive/features/profile/profile_models.dart';
import 'package:gymhive/features/profile/profile_repository.dart';
import 'package:gymhive/infrastructure/api/gyms_api.dart';
import 'package:gymhive/infrastructure/api/points_api.dart';

final profileRepositoryProvider = Provider<ProfileRepository>(
  (ref) => RealProfileRepository(
    ref.watch(gymsApiProvider),
    ref.watch(pointsApiProvider),
  ),
);

/// The member's profile in the active gym. Read again after every save and
/// after a gym switch (it is gym-scoped).
final myProfileProvider = FutureProvider.autoDispose<MyProfile>((ref) {
  ref.watch(activeGymIdProvider);
  return ref.watch(profileRepositoryProvider).myProfile();
});

enum SaveStatus { idle, saving, saved, failure }

/// Saves the edit form: the profile fields, then the partner switch.
final saveProfileProvider =
    NotifierProvider.autoDispose<SaveProfileNotifier, SaveStatus>(
      SaveProfileNotifier.new,
    );

class SaveProfileNotifier extends Notifier<SaveStatus> {
  @override
  SaveStatus build() => SaveStatus.idle;

  Future<void> save(
    ProfileUpdate update, {
    required Preferences preferences,
  }) async {
    if (state == SaveStatus.saving) return;
    state = SaveStatus.saving;
    try {
      final repository = ref.read(profileRepositoryProvider);
      await repository.updateProfile(update);
      await repository.updatePreferences(preferences);
      ref.invalidate(myProfileProvider);
      state = SaveStatus.saved;
    } on Object {
      state = SaveStatus.failure;
    }
  }
}

/// Saves the privacy and preferences switches.
final savePreferencesProvider =
    NotifierProvider.autoDispose<SavePreferencesNotifier, SaveStatus>(
      SavePreferencesNotifier.new,
    );

class SavePreferencesNotifier extends Notifier<SaveStatus> {
  @override
  SaveStatus build() => SaveStatus.idle;

  Future<void> save(Preferences preferences) async {
    if (state == SaveStatus.saving) return;
    state = SaveStatus.saving;
    try {
      await ref.read(profileRepositoryProvider).updatePreferences(preferences);
      ref.invalidate(myProfileProvider);
      ref.read(preferencesRevisionProvider.notifier).bump();
      state = SaveStatus.saved;
    } on Object {
      state = SaveStatus.failure;
    }
  }
}
