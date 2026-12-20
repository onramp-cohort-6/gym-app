import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:go_router/go_router.dart';
import 'package:gymhive/app/router.dart';
import 'package:gymhive/features/chats/chats_models.dart';
import 'package:gymhive/features/chats/chats_providers.dart';
import 'package:gymhive/features/chats/sections/conversation_row.dart';
import 'package:gymhive/kit/kit.dart';
import 'package:gymhive/l10n/generated/app_localizations.dart';
import 'package:material_symbols_icons/symbols.dart';
import 'package:material_ui/material_ui.dart';

/// The Chats tab: the gym's General channel and the member's partner chats,
/// with a way to partner requests and to find training partners.
class ChatsPage extends ConsumerWidget {
  const ChatsPage({super.key});

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final l10n = AppLocalizations.of(context);
    final textTheme = Theme.of(context).textTheme;
    final conversations = ref.watch(conversationsProvider);
    final filter = ref.watch(chatFilterProvider);

    void open(ConversationSummary c) {
      // Opening a conversation clears its unread count.
      markConversationRead(ref, c.id);
      context.go(
        c.type == ConversationType.gymChannel
            ? AppRoutes.generalChannel
            : AppRoutes.directChat(c.id),
      );
    }

    Widget heading(String text) => Padding(
      padding: const EdgeInsetsDirectional.fromSTEB(
        AppSpacing.lg,
        AppSpacing.lg,
        AppSpacing.lg,
        AppSpacing.xs,
      ),
      child: Text(
        text,
        style: textTheme.labelMedium!.copyWith(
          color: AppColors.onSurfaceVariant,
        ),
      ),
    );

    return Scaffold(
      appBar: AppTopBar(title: l10n.navChats),
      body: SafeArea(
        top: false,
        child: switch (conversations) {
          AsyncData(:final value) => ListView(
            children: [
              Padding(
                padding: const EdgeInsetsDirectional.all(AppSpacing.lg),
                child: Wrap(
                  spacing: AppSpacing.sm,
                  children: [
                    for (final (value, label) in [
                      (ChatFilter.all, l10n.chatsFilterAll),
                      (ChatFilter.channels, l10n.chatsFilterChannels),
                      (ChatFilter.partners, l10n.chatsFilterPartners),
                    ])
                      AppFilterChip(
                        label: label,
                        isSelected: filter == value,
                        onSelected: (_) =>
                            ref.read(chatFilterProvider.notifier).select(value),
                      ),
                  ],
                ),
              ),
              ..._sections(context, l10n, value, filter, open, heading),
              ListTile(
                title: Text(l10n.chatsPartnerRequests),
                leading: const Icon(Symbols.group_add),
                trailing: const Icon(Symbols.chevron_right),
                onTap: () => context.go(AppRoutes.partnerRequests),
              ),
              Padding(
                padding: const EdgeInsetsDirectional.all(AppSpacing.lg),
                child: AppButton(
                  label: l10n.chatsFindPartners,
                  icon: Symbols.search,
                  variant: AppButtonVariant.secondary,
                  onPressed: () => context.go(AppRoutes.partners),
                ),
              ),
            ],
          ),
          AsyncError() => AppStateView.error(
            onRetry: () => ref.invalidate(conversationsProvider),
          ),
          _ => const Column(
            children: [
              AppSkeletonListTile(),
              AppSkeletonListTile(),
              AppSkeletonListTile(),
            ],
          ),
        },
      ),
    );
  }

  List<Widget> _sections(
    BuildContext context,
    AppLocalizations l10n,
    List<ConversationSummary> all,
    ChatFilter filter,
    void Function(ConversationSummary) open,
    Widget Function(String) heading,
  ) {
    final channels = all
        .where((c) => c.type == ConversationType.gymChannel)
        .toList();
    final direct = all.where((c) => c.type == ConversationType.direct).toList();
    final showChannels = filter != ChatFilter.partners;
    final showDirect = filter != ChatFilter.channels;
    return [
      if (showChannels && channels.isNotEmpty) ...[
        heading(l10n.chatsChannels),
        for (final c in channels)
          ConversationRow(conversation: c, onTap: () => open(c)),
      ],
      if (showDirect) ...[
        heading(l10n.chatsDirect),
        if (direct.isEmpty)
          AppStateView.empty(
            isCompact: true,
            icon: Symbols.forum,
            title: l10n.chatsDirectEmptyTitle,
            message: l10n.chatsDirectEmptyMessage,
          )
        else
          for (final c in direct)
            ConversationRow(conversation: c, onTap: () => open(c)),
      ],
    ];
  }
}
