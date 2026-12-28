import 'package:gymhive/features/chats/chats_models.dart';
import 'package:gymhive/kit/kit.dart';
import 'package:gymhive/l10n/generated/app_localizations.dart';
import 'package:intl/intl.dart';
import 'package:material_symbols_icons/symbols.dart';
import 'package:material_ui/material_ui.dart';

/// One conversation: avatar or channel icon, name, last message, time, unread.
class ConversationRow extends StatelessWidget {
  const ConversationRow({
    required this.conversation,
    required this.onTap,
    super.key,
  });

  final ConversationSummary conversation;
  final VoidCallback onTap;

  @override
  Widget build(BuildContext context) {
    final l10n = AppLocalizations.of(context);
    final textTheme = Theme.of(context).textTheme;
    final isChannel = conversation.type == ConversationType.gymChannel;
    final unread = conversation.unreadCount;
    final time = conversation.lastMessageAt;
    return AppListTile(
      title: isChannel ? '# ${conversation.title}' : conversation.title,
      subtitle: conversation.isLastMessageDeleted
          ? l10n.chatMessageDeleted
          : conversation.lastMessage,
      leading: isChannel
          ? const CircleAvatar(
              backgroundColor: AppColors.surfaceElevated,
              child: Icon(Symbols.tag, color: AppColors.accent),
            )
          : AppAvatar(name: conversation.title),
      trailing: Column(
        mainAxisAlignment: MainAxisAlignment.center,
        crossAxisAlignment: CrossAxisAlignment.end,
        children: [
          if (time != null)
            Text(_time(context, time), style: textTheme.labelSmall),
          if (unread > 0 && !conversation.isMuted)
            Semantics(
              label: l10n.chatsUnread(unread),
              child: AppStatusBadge(label: '$unread', status: AppStatus.accent),
            )
          else if (conversation.isMuted)
            const Icon(Symbols.notifications_off, size: 16),
        ],
      ),
      onTap: onTap,
    );
  }

  /// Time today, otherwise the date, in the app language with Western digits.
  String _time(BuildContext context, DateTime time) {
    final language = Localizations.localeOf(context).languageCode;
    final now = DateTime.now();
    final isToday =
        now.year == time.year && now.month == time.month && now.day == time.day;
    return (isToday ? DateFormat.jm(language) : DateFormat.MMMd(language))
        .format(time);
  }
}
