import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:go_router/go_router.dart';
import 'package:gymhive/app/router.dart';
import 'package:gymhive/features/leaderboard/leaderboard_providers.dart';
import 'package:gymhive/features/leaderboard/sections/leaderboard_list.dart';
import 'package:gymhive/features/leaderboard/sections/my_rank_card.dart';
import 'package:gymhive/infrastructure/api/points_api.dart';
import 'package:gymhive/kit/kit.dart';
import 'package:gymhive/l10n/generated/app_localizations.dart';
import 'package:intl/intl.dart';
import 'package:material_symbols_icons/symbols.dart';
import 'package:material_ui/material_ui.dart';

/// Screen 24: the month's and the all-time top ten, plus the member's rank.
class LeaderboardPage extends ConsumerStatefulWidget {
  const LeaderboardPage({super.key});

  @override
  ConsumerState<LeaderboardPage> createState() => _LeaderboardPageState();
}

class _LeaderboardPageState extends ConsumerState<LeaderboardPage> {
  static const _periods = [LeaderboardPeriod.month, LeaderboardPeriod.all];
  var _selected = 0;

  @override
  Widget build(BuildContext context) {
    final l10n = AppLocalizations.of(context);
    final provider = leaderboardProvider(_periods[_selected]);
    void openPrivacy() => context.push(AppRoutes.privacy);

    return Scaffold(
      appBar: AppTopBar(
        title: l10n.leaderboardTitle,
        actions: [
          AppIconButton(
            icon: Symbols.visibility,
            label: l10n.leaderboardPrivacy,
            onPressed: openPrivacy,
          ),
        ],
      ),
      body: SafeArea(
        top: false,
        child: Column(
          children: [
            Padding(
              padding: const EdgeInsetsDirectional.fromSTEB(
                AppSpacing.page,
                AppSpacing.sm,
                AppSpacing.page,
                0,
              ),
              child: AppTabs(
                labels: [l10n.leaderboardMonth, l10n.leaderboardAllTime],
                selectedIndex: _selected,
                onSelected: (index) => setState(() => _selected = index),
              ),
            ),
            Expanded(
              child: switch (ref.watch(provider)) {
                AsyncData(:final value) => RefreshIndicator(
                  onRefresh: () => ref.refresh(provider.future),
                  child: _board(context, value, openPrivacy),
                ),
                AsyncError(:final error) => _failure(
                  error,
                  () => ref.invalidate(provider),
                ),
                _ => const AppStateView.loading(),
              },
            ),
          ],
        ),
      ),
    );
  }

  Widget _board(
    BuildContext context,
    LeaderboardDto board,
    VoidCallback openPrivacy,
  ) {
    final l10n = AppLocalizations.of(context);
    final textTheme = Theme.of(context).textTheme;
    final month = board.periodStartDate;

    return ListView(
      physics: const AlwaysScrollableScrollPhysics(),
      padding: const EdgeInsetsDirectional.all(AppSpacing.page),
      children: [
        if (month != null)
          Text(
            l10n.leaderboardPeriod(
              (DateFormat.yMMMM(Localizations.localeOf(context).languageCode)
                    ..useNativeDigits = false)
                  .format(DateTime(month.year, month.month)),
            ),
            style: textTheme.labelMedium!.copyWith(color: AppColors.accent),
          ),
        Text(l10n.leaderboardTiesNote, style: textTheme.bodySmall),
        const SizedBox(height: AppSpacing.md),
        MyRankCard(me: board.me, onOpenPrivacy: openPrivacy),
        const SizedBox(height: AppSpacing.md),
        if (board.entries.isEmpty)
          AppStateView.empty(
            icon: Symbols.leaderboard,
            title: l10n.leaderboardEmptyTitle,
            message: l10n.leaderboardEmptyMessage,
          )
        else
          LeaderboardList(entries: board.entries),
      ],
    );
  }

  static Widget _failure(Object error, VoidCallback onRetry) {
    if (error is ApiException) {
      if (error.isNotBuilt) return const AppStateView.comingSoon();
      if (error.kind == ApiFailureKind.network) {
        return AppStateView.offline(onRetry: onRetry);
      }
      if (error.status == 403) return const AppStateView.permissionDenied();
    }
    return AppStateView.error(onRetry: onRetry);
  }
}
