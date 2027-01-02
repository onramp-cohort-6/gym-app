import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:go_router/go_router.dart';
import 'package:gymhive/app/router.dart';
import 'package:gymhive/app/session_provider.dart';
import 'package:gymhive/features/join_gym/join_gym_models.dart';
import 'package:gymhive/features/join_gym/join_gym_providers.dart';
import 'package:gymhive/features/join_gym/sections/code_form.dart';
import 'package:gymhive/features/join_gym/sections/gym_preview_card.dart';
import 'package:gymhive/kit/kit.dart';
import 'package:gymhive/l10n/generated/app_localizations.dart';
import 'package:material_ui/material_ui.dart';

/// Join a gym with its code: enter the code, see the gym, confirm. Nothing is joined before the confirm.
class JoinGymPage extends ConsumerWidget {
  const JoinGymPage({super.key});

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final l10n = AppLocalizations.of(context);
    final state = ref.watch(joinGymProvider);
    final notifier = ref.read(joinGymProvider.notifier);

    // A member who already has a gym is not redirected by the session, so
    // joining a second gym sends them Home from here. A request that needs
    // approval is redirected to the waiting page by the session only when the
    // member has no gym; a member who has one stays in it and is told the
    // request was sent.
    ref.listen(joinGymProvider, (_, next) {
      if (next.status == JoinStatus.joined) context.go(AppRoutes.home);
      if (next.status == JoinStatus.pending &&
          ref.read(sessionProvider).hasGym) {
        showAppSnackBar(context, l10n.joinRequestSentSecondGym);
        context.go(AppRoutes.home);
      }
    });

    return Scaffold(
      appBar: AppTopBar(title: l10n.screenJoinGym),
      body: SafeArea(
        top: false,
        child: SingleChildScrollView(
          padding: const EdgeInsetsDirectional.all(AppSpacing.lg),
          child: Column(
            crossAxisAlignment: CrossAxisAlignment.stretch,
            children: [
              Text(
                l10n.joinGymSubtitle,
                style: Theme.of(context).textTheme.bodyMedium,
              ),
              const SizedBox(height: AppSpacing.xl),
              if (state.failure != null) ...[
                AppBanner(
                  message: _failureMessage(l10n, state.failure!),
                  status: AppStatus.error,
                ),
                const SizedBox(height: AppSpacing.lg),
              ],
              if (state.failure == JoinFailure.notOpened)
                AppButton(
                  label: l10n.joinOpenGym,
                  isLoading: state.isBusy,
                  onPressed: notifier.openJoinedGym,
                )
              else
                CodeForm(
                  // A join with no gym shown has only this button to show it is running.
                  isLoading: state.isBusy && state.preview == null,
                  onSubmit: notifier.find,
                  // A new code means the gym shown is no longer the one asked for.
                  onChanged: state.preview == null || state.isBusy
                      ? null
                      : notifier.reset,
                ),
              if (state.preview != null &&
                  state.failure != JoinFailure.notOpened) ...[
                const SizedBox(height: AppSpacing.lg),
                GymPreviewCard(
                  preview: state.preview!,
                  isLoading: state.status == JoinStatus.joining,
                  onConfirm: notifier.confirm,
                ),
              ],
              const SizedBox(height: AppSpacing.md),
              TextButton(
                onPressed: () => context.push(AppRoutes.directory),
                child: Text(l10n.screenBrowseGyms),
              ),
              TextButton(
                onPressed: () => context.push(AppRoutes.joinRequests),
                child: Text(l10n.screenJoinRequests),
              ),
              if (!ref.watch(sessionProvider.select((s) => s.hasGym)))
                TextButton(
                  onPressed: () => context.push(AppRoutes.notices),
                  child: Text(l10n.notifications),
                ),
            ],
          ),
        ),
      ),
    );
  }
}

String _failureMessage(AppLocalizations l10n, JoinFailure failure) =>
    switch (failure) {
      JoinFailure.invalidCode => l10n.joinErrorInvalidCode,
      JoinFailure.alreadyMember => l10n.joinErrorAlreadyMember,
      JoinFailure.network => l10n.joinErrorNetwork,
      JoinFailure.notAllowed => l10n.joinErrorNotAllowed,
      JoinFailure.tooManyTries => l10n.joinErrorTooMany,
      JoinFailure.notOpened => l10n.joinErrorNotOpened,
      JoinFailure.failed => l10n.joinErrorFailed,
    };
