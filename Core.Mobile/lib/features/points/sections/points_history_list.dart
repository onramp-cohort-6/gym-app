import 'package:gymhive/features/points/points_models.dart';
import 'package:gymhive/kit/kit.dart';
import 'package:gymhive/l10n/generated/app_localizations.dart';
import 'package:intl/intl.dart';
import 'package:material_symbols_icons/symbols.dart';
import 'package:material_ui/material_ui.dart';

/// Screen 22: the read-only ledger, grouped by local date, newest first.
/// Rows show the server's title and detail, which explain double points and
/// daily-limit cuts.
class PointsHistoryList extends StatelessWidget {
  const PointsHistoryList({
    required this.header,
    required this.items,
    required this.hasMore,
    required this.onLoadMore,
    required this.now,
    super.key,
  });

  /// Shown above the rows: banners, balance and filters.
  final List<Widget> header;
  final List<PointsTransaction> items;
  final bool hasMore;
  final VoidCallback onLoadMore;

  /// For the "Today" and "Yesterday" headers.
  final DateTime now;

  @override
  Widget build(BuildContext context) {
    final l10n = AppLocalizations.of(context);
    final language = Localizations.localeOf(context).languageCode;
    final dateFormat = DateFormat.MMMEd(language)..useNativeDigits = false;
    final today = DateUtils.dateOnly(now);

    String dayLabel(DateTime day) {
      // Calendar dates in UTC: local midnights are 23 hours apart across the
      // spring clock change.
      final daysAgo = DateTime.utc(
        today.year,
        today.month,
        today.day,
      ).difference(DateTime.utc(day.year, day.month, day.day)).inDays;
      if (daysAgo == 0) return l10n.today;
      if (daysAgo == 1) return l10n.yesterday;
      return dateFormat.format(day);
    }

    final rows = <Widget>[...header];
    DateTime? lastDay;
    for (final item in items) {
      final day = DateUtils.dateOnly(item.occurredAt.toLocal());
      if (day != lastDay) {
        rows.add(_DayHeader(label: dayLabel(day)));
        lastDay = day;
      }
      rows.add(_TransactionRow(transaction: item));
    }
    if (items.isEmpty && !hasMore) {
      rows.add(
        AppStateView.empty(
          icon: Symbols.receipt_long,
          title: l10n.pointsHistoryEmpty,
          isCompact: true,
        ),
      );
    }
    if (hasMore) rows.add(_LoadMore(onVisible: onLoadMore));

    return ListView(
      padding: EdgeInsetsDirectional.fromSTEB(
        AppSpacing.page,
        AppSpacing.sm,
        AppSpacing.page,
        AppSpacing.page + MediaQuery.paddingOf(context).bottom,
      ),
      children: rows,
    );
  }
}

class _DayHeader extends StatelessWidget {
  const _DayHeader({required this.label});

  final String label;

  @override
  Widget build(BuildContext context) {
    return Padding(
      padding: const EdgeInsetsDirectional.only(
        top: AppSpacing.lg,
        bottom: AppSpacing.xs,
      ),
      child: Semantics(
        header: true,
        child: Text(
          label,
          style: Theme.of(context).textTheme.titleSmall
              ?.copyWith(color: AppColors.onSurfaceVariant),
        ),
      ),
    );
  }
}

class _TransactionRow extends StatelessWidget {
  const _TransactionRow({required this.transaction});

  final PointsTransaction transaction;

  @override
  Widget build(BuildContext context) {
    final l10n = AppLocalizations.of(context);
    final numbers = NumberFormat.decimalPattern(
      Localizations.localeOf(context).languageCode,
    );
    final points = transaction.points;
    final earned = points >= 0;
    return AppListTile(
      leading: Icon(switch (transaction.reason) {
        PointsReason.rule => Symbols.bolt,
        PointsReason.shopSpend => Symbols.shopping_bag,
        PointsReason.shopRefund => Symbols.undo,
        PointsReason.staffAward => Symbols.verified_user,
        PointsReason.challengeBonus => Symbols.emoji_events,
        PointsReason.other => Symbols.toll,
      }, color: AppColors.accent),
      title: transaction.title,
      subtitle: transaction.detail,
      trailing: Text(
        earned
            ? l10n.pointsGained(numbers.format(points))
            : l10n.pointsLost(numbers.format(-points)),
        style: Theme.of(context).textTheme.titleSmall?.tabular
            .copyWith(color: earned ? AppColors.successForeground : null),
      ),
    );
  }
}

/// Asks for the next page as soon as it is built, which happens when the
/// list scrolls near its end.
class _LoadMore extends StatefulWidget {
  const _LoadMore({required this.onVisible});

  final VoidCallback onVisible;

  @override
  State<_LoadMore> createState() => _LoadMoreState();
}

class _LoadMoreState extends State<_LoadMore> {
  @override
  void initState() {
    super.initState();
    WidgetsBinding.instance.addPostFrameCallback((_) => widget.onVisible());
  }

  @override
  Widget build(BuildContext context) => const Padding(
    padding: EdgeInsetsDirectional.all(AppSpacing.lg),
    child: Center(child: CircularProgressIndicator()),
  );
}
