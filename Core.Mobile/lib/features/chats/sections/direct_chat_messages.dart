import 'package:gymhive/features/chats/chats_models.dart';
import 'package:gymhive/features/chats/sections/message_bubble.dart';
import 'package:gymhive/kit/kit.dart';
import 'package:gymhive/l10n/generated/app_localizations.dart';
import 'package:material_symbols_icons/symbols.dart';
import 'package:material_ui/material_ui.dart';

/// The messages of a direct chat, newest at the bottom. Pulling down at the top
/// reads the chat again.
class DirectChatMessages extends StatelessWidget {
  const DirectChatMessages({
    required this.chat,
    required this.onRefresh,
    required this.onLoadOlder,
    required this.onDelete,
    required this.onReport,
    super.key,
  });

  final DirectChatState chat;
  final Future<void> Function() onRefresh;
  final VoidCallback onLoadOlder;
  final void Function(ChatMessage message) onDelete;
  final void Function(ChatMessage message) onReport;

  static const _bottom = ValueKey('direct-chat-bottom');

  @override
  Widget build(BuildContext context) {
    final l10n = AppLocalizations.of(context);
    final seen = chat.seenMessageId;
    return RefreshIndicator(
      onRefresh: onRefresh,
      // Anchored at the bottom, so the chat opens on the newest message. A
      // reversed list would do that too, but its pull to refresh does not work.
      child: CustomScrollView(
        anchor: 1,
        center: _bottom,
        physics: const AlwaysScrollableScrollPhysics(),
        slivers: [
          // Before the centre a list grows upwards: its first child is lowest.
          SliverList.list(
            children: [
              const SizedBox(height: AppSpacing.md),
              if (chat.messages.isEmpty)
                AppStateView.empty(
                  icon: Symbols.forum,
                  title: l10n.chatEmptyTitle,
                  message: l10n.chatDirectEmptyMessage(chat.partnerName),
                ),
              for (final m in chat.messages.reversed) ...[
                // Growing upwards: what comes first here is below the bubble.
                if (m.id == seen)
                  Align(
                    alignment: AlignmentDirectional.centerEnd,
                    child: Padding(
                      padding: const EdgeInsetsDirectional.only(
                        end: AppSpacing.lg,
                      ),
                      child: Text(
                        l10n.chatSeen,
                        style: Theme.of(context).textTheme.labelSmall!
                            .copyWith(color: AppColors.onSurfaceVariant),
                      ),
                    ),
                  ),
                MessageBubble(
                  key: ValueKey(m.id),
                  message: m,
                  onDelete: m.isMine && !chat.isReadOnly
                      ? () => onDelete(m)
                      : null,
                  onReport: m.isMine ? null : () => onReport(m),
                ),
              ],
              if (chat.nextCursor != null)
                Padding(
                  padding: const EdgeInsetsDirectional.all(AppSpacing.md),
                  child: AppButton(
                    label: l10n.chatLoadOlder,
                    variant: AppButtonVariant.secondary,
                    isLoading: chat.isLoadingOlder,
                    onPressed: onLoadOlder,
                  ),
                ),
            ],
          ),
          const SliverToBoxAdapter(key: _bottom, child: SizedBox.shrink()),
        ],
      ),
    );
  }
}
