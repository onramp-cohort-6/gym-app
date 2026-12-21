import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:go_router/go_router.dart';
import 'package:gymhive/features/profile/profile_models.dart';
import 'package:gymhive/features/profile/profile_providers.dart';
import 'package:gymhive/features/profile/sections/preferences_form.dart';
import 'package:gymhive/kit/kit.dart';
import 'package:gymhive/l10n/generated/app_localizations.dart';
import 'package:material_ui/material_ui.dart';

/// The four switches that apply to this gym membership only.
class PrivacyPage extends ConsumerWidget {
  const PrivacyPage({super.key});

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final l10n = AppLocalizations.of(context);
    final profile = ref.watch(myProfileProvider);
    final status = ref.watch(savePreferencesProvider);

    ref.listen(savePreferencesProvider, (_, next) {
      if (next == SaveStatus.saved) {
        showAppSnackBar(
          context,
          l10n.preferencesSaved,
          status: AppStatus.success,
        );
        context.pop();
      }
    });

    return Scaffold(
      appBar: AppTopBar(title: l10n.screenPrivacy),
      body: SafeArea(
        top: false,
        child: switch (profile) {
          AsyncData(:final value) => SingleChildScrollView(
            padding: const EdgeInsetsDirectional.all(AppSpacing.lg),
            child: Column(
              crossAxisAlignment: CrossAxisAlignment.stretch,
              children: [
                AppBanner(message: l10n.privacyNote),
                const SizedBox(height: AppSpacing.lg),
                if (status == SaveStatus.failure) ...[
                  AppBanner(
                    message: l10n.preferencesSaveError,
                    status: AppStatus.error,
                  ),
                  const SizedBox(height: AppSpacing.lg),
                ],
                PreferencesForm(
                  initial: Preferences(
                    lookingForPartner: value.lookingForPartner,
                    showOnLeaderboard: value.showOnLeaderboard,
                    pushEnabled: value.pushEnabled,
                    inAppEnabled: value.inAppEnabled,
                  ),
                  isSaving: status == SaveStatus.saving,
                  onSave: ref.read(savePreferencesProvider.notifier).save,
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
