import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:go_router/go_router.dart';
import 'package:gymhive/app/active_gym_provider.dart';
import 'package:gymhive/app/feature_switches.dart';
import 'package:gymhive/app/router.dart';
import 'package:gymhive/features/partners/partners_models.dart';
import 'package:gymhive/features/partners/partners_providers.dart';
import 'package:gymhive/features/partners/sections/partner_card.dart';
import 'package:gymhive/features/partners/sections/partner_filters_bar.dart';
import 'package:gymhive/features/partners/sections/requests_button.dart';
import 'package:gymhive/infrastructure/api/partners_api.dart';
import 'package:gymhive/kit/kit.dart';
import 'package:gymhive/l10n/generated/app_localizations.dart';
import 'package:material_symbols_icons/symbols.dart';
import 'package:material_ui/material_ui.dart';

/// Members of the gym who are looking for a training partner (design 29).
class PartnersPage extends ConsumerWidget {
  const PartnersPage({super.key});

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final l10n = AppLocalizations.of(context);
    final isOn = ref
        .watch(featureSwitchesProvider)
        .isEnabled(FeatureKeys.trainTogether);
    return Scaffold(
      appBar: AppTopBar(
        title: l10n.screenFindPartners,
        actions: [if (isOn) const RequestsButton()],
      ),
      body: SafeArea(
        top: false,
        child: isOn ? const _Search() : const AppStateView.comingSoon(),
      ),
    );
  }
}

class _Search extends ConsumerWidget {
  const _Search();

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final l10n = AppLocalizations.of(context);
    final filters = ref.watch(partnerFiltersProvider);
    final notifier = ref.read(partnerFiltersProvider.notifier);
    final results = ref.watch(partnerSearchProvider);
    void retry() => ref.invalidate(partnerSearchProvider);

    Future<void> loadMore() async {
      final loaded = await ref.read(partnerSearchProvider.notifier).loadMore();
      if (!loaded && context.mounted) {
        showAppSnackBar(
          context,
          l10n.partnersLoadMoreFailed,
          status: AppStatus.error,
        );
      }
    }

    return ListView(
      padding: const EdgeInsetsDirectional.all(AppSpacing.lg),
      children: [
        Text(
          l10n.partnersIntro,
          style: Theme.of(context).textTheme.bodySmall!
              .copyWith(color: AppColors.onSurfaceVariant),
        ),
        const SizedBox(height: AppSpacing.lg),
        PartnerFiltersBar(
          // A gym switch empties the field with the filters.
          key: ValueKey(ref.watch(activeGymIdProvider)),
          filters: filters,
          onSearch: notifier.search,
          onLevel: notifier.toggleLevel,
          onTime: notifier.toggleTime,
        ),
        const SizedBox(height: AppSpacing.lg),
        if (ref
            .watch(featureSwitchesProvider)
            .isEnabled(FeatureKeys.buddyMatching)) ...[
          AppCard(
            padding: EdgeInsetsDirectional.zero,
            child: AppListTile(
              leading: const Icon(Symbols.auto_awesome),
              title: l10n.partnersBuddyTitle,
              subtitle: l10n.partnersBuddySubtitle,
              trailing: const Icon(Symbols.arrow_forward),
              onTap: () => context.push(AppRoutes.buddies),
            ),
          ),
          const SizedBox(height: AppSpacing.lg),
        ],
        ...switch (results) {
          AsyncData(:final value) => _members(context, l10n, value, loadMore),
          AsyncError(:final error)
              when error is ApiException && error.isNotBuilt =>
            const [AppStateView.comingSoon()],
          AsyncError(:final error)
              when error is ApiException &&
                  error.kind == ApiFailureKind.network =>
            [AppStateView.offline(onRetry: retry)],
          AsyncError() => [AppStateView.error(onRetry: retry)],
          _ => const [
            AppSkeletonCard(),
            SizedBox(height: AppSpacing.md),
            AppSkeletonCard(),
          ],
        },
      ],
    );
  }

  List<Widget> _members(
    BuildContext context,
    AppLocalizations l10n,
    PartnerResults results,
    VoidCallback loadMore,
  ) {
    if (results.members.isEmpty) {
      return [
        AppStateView.empty(
          icon: Symbols.group,
          title: l10n.partnersEmptyTitle,
          message: l10n.partnersEmptyMessage,
        ),
      ];
    }
    return [
      for (final member in results.members)
        Padding(
          key: ValueKey(member.userId),
          padding: const EdgeInsetsDirectional.only(bottom: AppSpacing.md),
          child: PartnerCard(
            member: member,
            onViewProfile: () => context.push(AppRoutes.member(member.userId)),
            onTrainTogether: () => context.push(
              AppRoutes.trainTogether(member.userId),
              extra: member.displayName,
            ),
            onAnswer: () => context.push(AppRoutes.partnerRequests),
          ),
        ),
      if (results.nextCursor != null)
        AppButton(
          label: l10n.partnersLoadMore,
          variant: AppButtonVariant.secondary,
          isLoading: results.isLoadingMore,
          onPressed: loadMore,
        ),
    ];
  }
}
