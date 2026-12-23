import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:go_router/go_router.dart';
import 'package:gymhive/app/feature_switches.dart';
import 'package:gymhive/app/router.dart';
import 'package:gymhive/features/challenges/challenges_providers.dart';
import 'package:gymhive/features/challenges/sections/challenge_card.dart';
import 'package:gymhive/features/challenges/sections/challenge_failure.dart';
import 'package:gymhive/infrastructure/api/challenges_api.dart';
import 'package:gymhive/kit/kit.dart';
import 'package:gymhive/l10n/generated/app_localizations.dart';
import 'package:material_symbols_icons/symbols.dart';
import 'package:material_ui/material_ui.dart';

/// The gym's challenges: active, joined and ended (design 25).
class ChallengesPage extends ConsumerStatefulWidget {
  const ChallengesPage({super.key});

  @override
  ConsumerState<ChallengesPage> createState() => _ChallengesPageState();
}

class _ChallengesPageState extends ConsumerState<ChallengesPage> {
  static const _joinedTab = 1;
  static const _endedTab = 2;
  var _tab = 0;

  @override
  Widget build(BuildContext context) {
    final l10n = AppLocalizations.of(context);
    final isOn = ref
        .watch(featureSwitchesProvider)
        .isEnabled(FeatureKeys.challenges);
    return Scaffold(
      appBar: AppTopBar(title: l10n.screenChallengeList),
      body: SafeArea(
        top: false,
        child: isOn ? _content(l10n) : const AppStateView.comingSoon(),
      ),
    );
  }

  Widget _content(AppLocalizations l10n) {
    final provider = challengesProvider(
      _tab == _endedTab ? ChallengeStatus.ended : ChallengeStatus.active,
    );
    return Column(
      children: [
        Padding(
          padding: const EdgeInsetsDirectional.fromSTEB(
            AppSpacing.page,
            AppSpacing.sm,
            AppSpacing.page,
            0,
          ),
          child: AppTabs(
            labels: [
              l10n.challengesActive,
              l10n.challengesJoined,
              l10n.challengesEnded,
            ],
            selectedIndex: _tab,
            onSelected: (index) => setState(() => _tab = index),
          ),
        ),
        Expanded(
          child: switch (ref.watch(provider)) {
            AsyncData(:final value) => RefreshIndicator(
              onRefresh: () => ref.refresh(provider.future),
              child: _list(l10n, [
                for (final challenge in value)
                  if (_tab != _joinedTab || challenge.joined) challenge,
              ]),
            ),
            AsyncError(:final error) => ChallengeFailure(
              error: error,
              onRetry: () => ref.invalidate(provider),
            ),
            _ => const AppStateView.loading(),
          },
        ),
      ],
    );
  }

  Widget _list(AppLocalizations l10n, List<ChallengeListItemDto> challenges) =>
      ListView(
        // A new tab starts at the top.
        key: ValueKey(_tab),
        physics: const AlwaysScrollableScrollPhysics(),
        padding: const EdgeInsetsDirectional.all(AppSpacing.page),
        children: [
          if (challenges.isEmpty)
            AppStateView.empty(
              icon: Symbols.emoji_events,
              title: switch (_tab) {
                _joinedTab => l10n.challengesEmptyJoined,
                _endedTab => l10n.challengesEmptyEnded,
                _ => l10n.challengesEmptyActive,
              },
            ),
          for (final challenge in challenges)
            Padding(
              key: ValueKey(challenge.id),
              padding: const EdgeInsetsDirectional.only(bottom: AppSpacing.lg),
              child: ChallengeCard(
                challenge: challenge,
                onTap: () => context.push(AppRoutes.challenge(challenge.id)),
              ),
            ),
        ],
      );
}
