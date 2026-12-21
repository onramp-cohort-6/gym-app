import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:go_router/go_router.dart';
import 'package:gymhive/features/profile/profile_models.dart';
import 'package:gymhive/features/profile/profile_providers.dart';
import 'package:gymhive/features/profile/sections/edit_profile_form.dart';
import 'package:gymhive/kit/kit.dart';
import 'package:gymhive/l10n/generated/app_localizations.dart';
import 'package:material_ui/material_ui.dart';

/// Edit the member's profile for the active gym.
class EditProfilePage extends ConsumerWidget {
  const EditProfilePage({super.key});

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final l10n = AppLocalizations.of(context);
    final profile = ref.watch(myProfileProvider);
    final status = ref.watch(saveProfileProvider);

    ref.listen(saveProfileProvider, (_, next) {
      if (next == SaveStatus.saved) {
        showAppSnackBar(context, l10n.profileSaved, status: AppStatus.success);
        context.pop();
      }
    });

    return Scaffold(
      appBar: AppTopBar(title: l10n.screenEditProfile),
      body: SafeArea(
        top: false,
        child: switch (profile) {
          AsyncData(:final value) => SingleChildScrollView(
            padding: const EdgeInsetsDirectional.all(AppSpacing.lg),
            child: Column(
              crossAxisAlignment: CrossAxisAlignment.stretch,
              children: [
                if (status == SaveStatus.failure) ...[
                  AppBanner(
                    message: l10n.profileSaveError,
                    status: AppStatus.error,
                  ),
                  const SizedBox(height: AppSpacing.lg),
                ],
                EditProfileForm(
                  profile: value,
                  isSaving: status == SaveStatus.saving,
                  onSave: (update, partner) => ref
                      .read(saveProfileProvider.notifier)
                      .save(
                        update,
                        preferences: Preferences(
                          lookingForPartner: partner,
                          showOnLeaderboard: value.showOnLeaderboard,
                          pushEnabled: value.pushEnabled,
                          inAppEnabled: value.inAppEnabled,
                        ),
                      ),
                ),
              ],
            ),
          ),
          AsyncError() => AppStateView.error(
            onRetry: () => ref.invalidate(myProfileProvider),
          ),
          _ => const AppStateView.loading(),
        },
      ),
    );
  }
}
