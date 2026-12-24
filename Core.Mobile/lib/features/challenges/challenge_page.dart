import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:gymhive/app/api_error_messages.dart';
import 'package:gymhive/app/feature_switches.dart';
import 'package:gymhive/features/challenges/challenges_providers.dart';
import 'package:gymhive/features/challenges/sections/challenge_failure.dart';
import 'package:gymhive/features/challenges/sections/challenge_overview.dart';
import 'package:gymhive/features/challenges/sections/my_challenge_card.dart';
import 'package:gymhive/features/challenges/sections/standings_card.dart';
import 'package:gymhive/infrastructure/api/challenges_api.dart';
import 'package:gymhive/kit/kit.dart';
import 'package:gymhive/l10n/generated/app_localizations.dart';
import 'package:material_ui/material_ui.dart';

/// One challenge: rules, rewards, the member's score, join or leave, and the
/// standings (design 26).
class ChallengePage extends ConsumerWidget {
  const ChallengePage({required this.challengeId, super.key});

  final String challengeId;

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final l10n = AppLocalizations.of(context);
    final isOn = ref
        .watch(featureSwitchesProvider)
        .isEnabled(FeatureKeys.challenges);
    return Scaffold(
      appBar: AppTopBar(title: l10n.screenChallengeDetail),
      body: SafeArea(
        top: false,
        child: isOn
            ? switch (ref.watch(challengeProvider(challengeId))) {
                AsyncData(:final value) => _Detail(challenge: value),
                AsyncError(:final error) => ChallengeFailure(
                  error: error,
                  onRetry: () => ref.invalidate(challengeProvider(challengeId)),
                ),
                _ => const AppStateView.loading(),
              }
            : const AppStateView.comingSoon(),
      ),
    );
  }
}

class _Detail extends ConsumerWidget {
  const _Detail({required this.challenge});

  final ChallengeDto challenge;

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final l10n = AppLocalizations.of(context);
    final id = challenge.id;
    final standings = standingsProvider(id);

    Future<void> setJoined({required bool joined}) async {
      final error = await ref
          .read(participationProvider(id).notifier)
          .set(joined: joined);
      if (error != null && context.mounted) {
        showAppSnackBar(
          context,
          apiErrorMessage(l10n, error),
          status: AppStatus.error,
        );
      }
    }

    Future<void> leave() async {
      final confirmed = await showAppConfirmDialog(
        context,
        title: l10n.challengeLeaveTitle,
        message: l10n.challengeLeaveMessage,
        confirmLabel: l10n.challengeLeave,
        isDestructive: true,
      );
      if (confirmed && context.mounted) await setJoined(joined: false);
    }

    return RefreshIndicator(
      onRefresh: () {
        ref.invalidate(standings);
        return ref.refresh(challengeProvider(id).future);
      },
      child: ListView(
        physics: const AlwaysScrollableScrollPhysics(),
        padding: const EdgeInsetsDirectional.all(AppSpacing.page),
        children: [
          ChallengeOverview(challenge: challenge),
          const SizedBox(height: AppSpacing.lg),
          MyChallengeCard(
            challenge: challenge,
            isSaving: ref.watch(participationProvider(id)),
            onJoin: () => setJoined(joined: true),
            onLeave: leave,
          ),
          const SizedBox(height: AppSpacing.xl),
          StandingsCard(
            standings: ref.watch(standings),
            onLoadMore: () => ref.read(standings.notifier).loadMore(),
            onRetry: () => ref.invalidate(standings),
          ),
        ],
      ),
    );
  }
}
