import 'package:gymhive/features/notifications/notifications_models.dart';
import 'package:gymhive/features/notifications/sections/notification_row.dart';
import 'package:gymhive/infrastructure/api/notifications_api.dart';
import 'package:gymhive/kit/kit.dart';
import 'package:gymhive/l10n/generated/app_localizations.dart';
import 'package:material_ui/material_ui.dart';

/// The loaded notifications under Today, Yesterday and Earlier, with a button
/// for the next page. Pulling down reads the list again.
class NotificationList extends StatelessWidget {
  const NotificationList({
    required this.inbox,
    required this.onOpen,
    required this.onLoadMore,
    required this.onRefresh,
    super.key,
  });

  final InboxState inbox;
  final ValueChanged<NotificationInboxRow> onOpen;
  final VoidCallback onLoadMore;
  final Future<void> Function() onRefresh;

  @override
  Widget build(BuildContext context) {
    final l10n = AppLocalizations.of(context);
    final now = DateTime.now();
    // A heading (InboxDay) before the first row of each day.
    final entries = <Object>[];
    InboxDay? day;
    for (final row in inbox.items) {
      final rowDay = inboxDayOf(row.deliveredAtUtc, now);
      if (rowDay != day) entries.add(day = rowDay);
      entries.add(row);
    }

    return RefreshIndicator(
      onRefresh: onRefresh,
      child: ListView.builder(
        physics: const AlwaysScrollableScrollPhysics(),
        padding: const EdgeInsetsDirectional.fromSTEB(
          AppSpacing.lg,
          0,
          AppSpacing.lg,
          AppSpacing.lg,
        ),
        itemCount: entries.length + (inbox.hasMore ? 1 : 0),
        itemBuilder: (context, index) {
          if (index == entries.length) {
            return AppButton(
              label: l10n.notificationsLoadMore,
              variant: AppButtonVariant.secondary,
              isLoading: inbox.isLoadingMore,
              onPressed: onLoadMore,
            );
          }
          return Padding(
            padding: const EdgeInsetsDirectional.only(bottom: AppSpacing.sm),
            child: switch (entries[index]) {
              final InboxDay day => Semantics(
                header: true,
                child: Text(
                  switch (day) {
                    InboxDay.today => l10n.notificationsToday,
                    InboxDay.yesterday => l10n.notificationsYesterday,
                    InboxDay.earlier => l10n.notificationsEarlier,
                  },
                  style: Theme.of(context).textTheme.labelLarge!
                      .copyWith(color: AppColors.onSurfaceVariant),
                ),
              ),
              final NotificationInboxRow row => NotificationRow(
                key: ValueKey(row.id),
                title: row.title,
                body: row.body,
                type: row.type.value,
                isRead: inbox.isRead(row),
                onTap: () => onOpen(row),
              ),
              _ => const SizedBox.shrink(),
            },
          );
        },
      ),
    );
  }
}
