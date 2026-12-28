import 'package:flutter/services.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:go_router/go_router.dart';
import 'package:gymhive/app/api_error_messages.dart';
import 'package:gymhive/app/router.dart';
import 'package:gymhive/app/session_provider.dart';
import 'package:gymhive/app/sign_in_return_provider.dart';
import 'package:gymhive/features/gym_directory/gym_directory_models.dart';
import 'package:gymhive/features/gym_directory/gym_directory_providers.dart';
import 'package:gymhive/features/gym_directory/join_requests_providers.dart';
import 'package:gymhive/features/gym_directory/sections/gym_profile_view.dart';
import 'package:gymhive/features/gym_directory/sections/join_request_section.dart';
import 'package:gymhive/kit/kit.dart';
import 'package:gymhive/l10n/generated/app_localizations.dart';
import 'package:material_symbols_icons/symbols.dart';
import 'package:material_ui/material_ui.dart';

/// One gym's public profile, with or without an account.
///
/// Under the profile: asking to join, which needs an account.
class GymProfilePage extends ConsumerWidget {
  const GymProfilePage({required this.gymId, super.key});

  final String gymId;

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final l10n = AppLocalizations.of(context);
    final repository = ref.watch(gymDirectoryRepositoryProvider);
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
          (AsyncError(:final error), _) ||
          (_, AsyncError(:final error)) => AppStateView.error(
            message: apiErrorMessage(l10n, error),
            onRetry: retry,
          ),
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
                  _JoinRequest(gymId: gymId),
                ],
              ),
            ),
          _ => const Column(children: [AppSkeletonCard(), AppSkeletonCard()]),
        },
      ),
    );
  }
}

class _JoinRequest extends ConsumerWidget {
  const _JoinRequest({required this.gymId});

  final String gymId;

  @override
  Widget build(BuildContext context, WidgetRef ref) =>
      JoinRequestSection(view: _view(context, ref));

  JoinRequestView _view(BuildContext context, WidgetRef ref) {
    final l10n = AppLocalizations.of(context);
    if (!ref.watch(sessionProvider.select((session) => session.signedIn))) {
      // Signing in comes back here; backing out forgets that.
      Future<void> open(String path) async {
        final back = ref.read(signInReturnProvider)
          ..path = AppRoutes.directoryGym(gymId);
        await context.push<void>(path);
        back.path = null;
      }

      return JoinRequestSignedOut(
        onSignIn: () => open(AppRoutes.signIn),
        onCreateAccount: () => open(AppRoutes.signUp),
      );
    }
    final repository = ref.watch(joinRequestRepositoryProvider);
    if (repository == null) return const JoinRequestComingSoon();

    void openRequests() => context.push(AppRoutes.joinRequests);
    final send = ref.watch(sendJoinRequestProvider(gymId));
    final notifier = ref.read(sendJoinRequestProvider(gymId).notifier);
    switch (ref.watch(myJoinRequestsProvider)) {
      case AsyncError(:final error):
        return JoinRequestLoadFailed(
          message: apiErrorMessage(l10n, error),
          onRetry: () => ref.invalidate(myJoinRequestsProvider),
        );
      case AsyncData(:final value):
        if (value.any((request) => request.gymId == gymId)) {
          return JoinRequestWaiting(onOpenRequests: openRequests);
        }
        final error = send.error;
        return JoinRequestReady(
          isSending: send.isSending,
          onSend: notifier.send,
          onOpenRequests: openRequests,
          errorMessage: error == null ? null : apiErrorMessage(l10n, error),
          onVerifyEmail: error != null && isEmailNotVerified(error)
              ? () async {
                  await context.push<void>(AppRoutes.verifyEmail);
                  if (context.mounted) notifier.clear();
                }
              : null,
        );
      default:
        return const JoinRequestLoading();
    }
  }
}
