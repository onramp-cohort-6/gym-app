import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:gymhive/app/feature_switches.dart';
import 'package:gymhive/app/router.dart';
import 'package:gymhive/features/explore/sections/explore_card.dart';
import 'package:gymhive/kit/kit.dart';
import 'package:gymhive/l10n/generated/app_localizations.dart';
import 'package:material_symbols_icons/symbols.dart';
import 'package:material_ui/material_ui.dart';

/// The Explore tab: a card for each club feature the member can use. A card
/// whose feature switch is off is not shown.
class ExplorePage extends ConsumerWidget {
  const ExplorePage({super.key});

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final l10n = AppLocalizations.of(context);
    final switches = ref.watch(featureSwitchesProvider);

    // `feature` is null for a card with no switch of its own.
    final cards = <({String? feature, ExploreCard card})>[
      (
        feature: FeatureKeys.challenges,
        card: ExploreCard(
          icon: Symbols.emoji_events,
          title: l10n.exploreChallenges,
          subtitle: l10n.exploreChallengesSubtitle,
          route: AppRoutes.challenges,
        ),
      ),
      (
        feature: FeatureKeys.checkIn,
        card: ExploreCard(
          icon: Symbols.leaderboard,
          title: l10n.exploreLeaderboard,
          subtitle: l10n.exploreLeaderboardSubtitle,
          route: AppRoutes.leaderboard,
        ),
      ),
      (
        feature: FeatureKeys.aiCoach,
        card: ExploreCard(
          icon: Symbols.smart_toy,
          title: l10n.exploreAiCoach,
          subtitle: l10n.exploreAiCoachSubtitle,
          route: AppRoutes.coach,
        ),
      ),
      (
        feature: FeatureKeys.aiAssistant,
        card: ExploreCard(
          icon: Symbols.support_agent,
          title: l10n.exploreAssistant,
          subtitle: l10n.exploreAssistantSubtitle,
          route: AppRoutes.assistant,
        ),
      ),
      (
        feature: FeatureKeys.services,
        card: ExploreCard(
          icon: Symbols.fitness_center,
          title: l10n.exploreServices,
          subtitle: l10n.exploreServicesSubtitle,
          route: AppRoutes.services,
        ),
      ),
      (
        feature: FeatureKeys.trainTogether,
        card: ExploreCard(
          icon: Symbols.person_search,
          title: l10n.explorePartners,
          subtitle: l10n.explorePartnersSubtitle,
          route: AppRoutes.partners,
        ),
      ),
      (
        feature: FeatureKeys.shop,
        card: ExploreCard(
          icon: Symbols.shopping_bag,
          title: l10n.exploreShop,
          subtitle: l10n.exploreShopSubtitle,
          route: AppRoutes.shop,
        ),
      ),
    ];
    final shown = [
      for (final c in cards)
        if (c.feature == null || switches.isEnabled(c.feature!)) c.card,
    ];

    return Scaffold(
      appBar: AppTopBar(title: l10n.navExplore),
      body: SafeArea(
        top: false,
        child: shown.isEmpty
            ? AppStateView.empty(
                icon: Symbols.explore,
                title: l10n.exploreEmptyTitle,
                message: l10n.exploreEmptyMessage,
              )
            : ListView(
                padding: const EdgeInsetsDirectional.all(AppSpacing.lg),
                children: [
                  Text(
                    l10n.exploreSubtitle,
                    style: Theme.of(context).textTheme.bodyMedium,
                  ),
                  const SizedBox(height: AppSpacing.lg),
                  for (final card in shown) ...[
                    card,
                    const SizedBox(height: AppSpacing.md),
                  ],
                ],
              ),
      ),
    );
  }
}
