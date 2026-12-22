import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:go_router/go_router.dart';
import 'package:gymhive/features/notifications/notifications_models.dart';
import 'package:gymhive/features/notifications/notifications_providers.dart';
import 'package:gymhive/features/notifications/sections/notification_list.dart';
import 'package:gymhive/infrastructure/api/notifications_api.dart';
import 'package:gymhive/kit/kit.dart';
import 'package:gymhive/l10n/generated/app_localizations.dart';
import 'package:material_symbols_icons/symbols.dart';
import 'package:material_ui/material_ui.dart';

/// The member's notifications, with read and read-all. The server does not
/// filter them by gym yet: every gym's are listed and marked read.
class NotificationsPage extends ConsumerWidget {
  const NotificationsPage({super.key});

  /// Says so when [action] did not reach the server.
  Future<void> _report(BuildContext context, Future<bool> action) async {
    final ok = await action;
    if (ok || !context.mounted) return;
    showAppSnackBar(
      context,
      AppLocalizations.of(context).notificationsActionError,
      status: AppStatus.error,
    );
  }

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final l10n = AppLocalizations.of(context);
    final filter = ref.watch(inboxFilterProvider);
    final inbox = ref.watch(inboxProvider);
    final unread = inbox.value?.unreadCount ?? 0;

    return Scaffold(
      appBar: AppTopBar(title: l10n.notifications),
      body: SafeArea(
        top: false,
        child: Column(
          children: [
            Padding(
              padding: const EdgeInsetsDirectional.fromSTEB(
                AppSpacing.lg,
                AppSpacing.lg,
                AppSpacing.lg,
                AppSpacing.sm,
              ),
              child: AppTabs(
                labels: [
                  l10n.notificationsTabAll,
                  unread > 0
                      ? l10n.notificationsTabUnreadCount(unread)
                      : l10n.notificationsTabUnread,
                ],
                selectedIndex: filter == InboxFilter.unread ? 1 : 0,
                onSelected: (index) => ref
                    .read(inboxFilterProvider.notifier)
                    .select(index == 1 ? InboxFilter.unread : InboxFilter.all),
              ),
            ),
            if (unread > 0)
              Align(
                alignment: AlignmentDirectional.centerEnd,
                child: AppButton(
                  label: l10n.notificationsMarkAllRead,
                  variant: AppButtonVariant.link,
                  expand: false,
                  isLoading: inbox.value?.isMarkingAll ?? false,
                  onPressed: () => _report(
                    context,
                    ref.read(inboxProvider.notifier).markAllRead(),
                  ),
                ),
              ),
            Expanded(
              child: switch (inbox) {
                AsyncData(:final value) when value.items.isEmpty =>
                  AppStateView.empty(
                    icon: Symbols.notifications,
                    title: filter == InboxFilter.unread
                        ? l10n.notificationsUnreadEmptyTitle
                        : l10n.notificationsEmptyTitle,
                    message: l10n.notificationsEmptyMessage,
                  ),
                AsyncData(:final value) => NotificationList(
                  inbox: value,
                  onOpen: (row) => _open(context, ref, value, row),
                  onLoadMore: () => _report(
                    context,
                    ref.read(inboxProvider.notifier).loadMore(),
                  ),
                  onRefresh: () async {
                    ref.invalidate(inboxProvider);
                    // A failure shows as the error state of the page.
                    await ref
                        .read(inboxProvider.future)
                        .then<void>((_) {}, onError: (Object _) {});
                  },
                ),
                AsyncError(:final error) => _failure(
                  error,
                  () => ref.invalidate(inboxProvider),
                ),
                _ => ListView(
                  physics: const NeverScrollableScrollPhysics(),
                  children: const [
                    AppSkeletonListTile(),
                    AppSkeletonListTile(),
                    AppSkeletonListTile(),
                  ],
                ),
              },
            ),
          ],
        ),
      ),
    );
  }

  void _open(
    BuildContext context,
    WidgetRef ref,
    InboxState inbox,
    NotificationInboxRow row,
  ) {
    if (!inbox.isRead(row)) {
      _report(context, ref.read(inboxProvider.notifier).markRead(row.id));
    }
    final destination = inboxDestination(row.link);
    if (destination != null) context.go(destination);
  }

  Widget _failure(Object error, VoidCallback onRetry) {
    if (error is ApiException) {
      if (error.kind == ApiFailureKind.network) {
        return AppStateView.offline(onRetry: onRetry);
      }
      if (error.status == 403) return const AppStateView.permissionDenied();
      if (error.isNotBuilt) return const AppStateView.comingSoon();
    }
    return AppStateView.error(onRetry: onRetry);
  }
}
