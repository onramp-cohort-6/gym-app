import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:gymhive/features/points/points_models.dart';
import 'package:gymhive/features/points/points_providers.dart';
import 'package:gymhive/features/points/sections/points_history_list.dart';
import 'package:gymhive/kit/kit.dart';
import 'package:gymhive/l10n/generated/app_localizations.dart';
import 'package:intl/intl.dart';
import 'package:material_ui/material_ui.dart';

/// Screen 22: the points history, with All, Earned and Spent filters.
class PointsHistoryPage extends ConsumerWidget {
  const PointsHistoryPage({super.key});

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final l10n = AppLocalizations.of(context);
    final repository = ref.watch(pointsRepositoryProvider);
    final appBar = AppTopBar(title: l10n.screenPointsHistory);
    if (repository == null) {
      return Scaffold(appBar: appBar, body: const AppStateView.comingSoon());
    }

    final direction = ref.watch(pointsDirectionProvider);
    final balance = ref.watch(myPointsProvider).value?.balance;
    final header = <Widget>[
      if (repository.usesSampleData) ...[
        AppBanner(message: l10n.sampleDataMessage),
        const SizedBox(height: AppSpacing.md),
      ],
      if (balance != null)
        AppCard(
          child: Column(
            crossAxisAlignment: CrossAxisAlignment.start,
            children: [
              Text(
                l10n.checkInBalance,
                style: Theme.of(context).textTheme.bodySmall
                    ?.copyWith(color: AppColors.onSurfaceVariant),
              ),
              Text(
                l10n.pointsValue(
                  NumberFormat.decimalPattern(
                    Localizations.localeOf(context).languageCode,
                  ).format(balance),
                ),
                style: Theme.of(context).textTheme.headlineMedium?.tabular,
              ),
            ],
          ),
        ),
      const SizedBox(height: AppSpacing.md),
      Wrap(
        spacing: AppSpacing.sm,
        runSpacing: AppSpacing.sm,
        children: [
          for (final (value, label) in [
            (null, l10n.pointsFilterAll),
            (PointsDirection.earned, l10n.pointsFilterEarned),
            (PointsDirection.spent, l10n.pointsFilterSpent),
          ])
            AppFilterChip(
              label: label,
              isSelected: direction == value,
              onSelected: (_) =>
                  ref.read(pointsDirectionProvider.notifier).select(value),
            ),
        ],
      ),
    ];

    return Scaffold(
      appBar: appBar,
      body: switch (ref.watch(pointsHistoryProvider)) {
        AsyncData(:final value) => RefreshIndicator(
          onRefresh: () => ref.refresh(pointsHistoryProvider.future),
          child: PointsHistoryList(
            header: header,
            items: value.items,
            hasMore: value.hasMore,
            onLoadMore: () =>
                ref.read(pointsHistoryProvider.notifier).loadMore(),
            now: DateTime.now(),
          ),
        ),
        AsyncError() => AppStateView.error(
          onRetry: () => ref.invalidate(pointsHistoryProvider),
        ),
        _ => const AppStateView.loading(),
      },
    );
  }
}
