import 'package:flutter/services.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:gymhive/features/gym_directory/gym_directory_models.dart';
import 'package:gymhive/features/gym_directory/gym_directory_providers.dart';
import 'package:gymhive/features/gym_directory/sections/gym_profile_view.dart';
import 'package:gymhive/kit/kit.dart';
import 'package:gymhive/l10n/generated/app_localizations.dart';
import 'package:material_symbols_icons/symbols.dart';
import 'package:material_ui/material_ui.dart';

/// One gym's public profile, with or without an account.
///
/// Sending a join request (#614) belongs under [GymProfileView], as its own
/// section of this feature.
class GymProfilePage extends ConsumerWidget {
  const GymProfilePage({required this.gymId, super.key});

  final String gymId;

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final l10n = AppLocalizations.of(context);
    final repository = ref.watch(gymDirectoryRepositoryProvider);
    if (repository == null) {
      return Scaffold(
        appBar: AppTopBar(title: l10n.screenGymProfile),
        body: const AppStateView.comingSoon(),
      );
    }

    final gym = ref.watch(directoryGymProvider(gymId));
    final options = ref.watch(directoryOptionsProvider);
    void retry() {
      ref
        ..invalidate(directoryOptionsProvider)
        ..invalidate(directoryGymProvider(gymId));
    }

    Future<void> copy(String text, String done) async {
      await Clipboard.setData(ClipboardData(text: text));
      if (!context.mounted) return;
      showAppSnackBar(context, done, status: AppStatus.success);
    }

    return Scaffold(
      appBar: AppTopBar(title: l10n.screenGymProfile),
      body: SafeArea(
        top: false,
        // The names of the city and the amenities come from the options, so
        // the profile waits for both.
        child: switch ((gym, options)) {
          (AsyncError(error: DirectoryGymNotFoundException()), _) =>
            AppStateView.empty(
              icon: Symbols.search_off,
              title: l10n.directoryGymNotFound,
              message: l10n.directoryGymNotFoundMessage,
            ),
          (AsyncError(), _) ||
          (_, AsyncError()) => AppStateView.error(onRetry: retry),
          (AsyncData(value: final found), AsyncData(value: final names)) =>
            SingleChildScrollView(
              padding: const EdgeInsetsDirectional.all(AppSpacing.page),
              child: Column(
                crossAxisAlignment: CrossAxisAlignment.stretch,
                spacing: AppSpacing.md,
                children: [
                  if (repository.usesSampleData)
                    AppBanner(message: l10n.sampleDataMessage),
                  GymProfileView(
                    gym: found,
                    options: names,
                    onCopyLocation: (text) =>
                        copy(text, l10n.directoryLocationCopied),
                    onCopyPhone: (text) =>
                        copy(text, l10n.directoryPhoneCopied),
                  ),
                ],
              ),
            ),
          _ => const Column(children: [AppSkeletonCard(), AppSkeletonCard()]),
        },
      ),
    );
  }
}
