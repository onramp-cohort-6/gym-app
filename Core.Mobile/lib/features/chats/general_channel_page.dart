import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:go_router/go_router.dart';
import 'package:gymhive/app/router.dart';
import 'package:gymhive/features/chats/channel_providers.dart';
import 'package:gymhive/features/chats/chats_models.dart';
import 'package:gymhive/features/chats/sections/composer.dart';
import 'package:gymhive/features/chats/sections/message_bubble.dart';
import 'package:gymhive/kit/kit.dart';
import 'package:gymhive/l10n/generated/app_localizations.dart';
import 'package:material_symbols_icons/symbols.dart';
import 'package:material_ui/material_ui.dart';

/// The gym's General channel: text messages from every member of the gym.
class GeneralChannelPage extends ConsumerStatefulWidget {
  const GeneralChannelPage({super.key});

  @override
  ConsumerState<GeneralChannelPage> createState() => _GeneralChannelPageState();
}

class _GeneralChannelPageState extends ConsumerState<GeneralChannelPage> {
  @override
  void didChangeDependencies() {
    super.didChangeDependencies();
    // Off while another tab is selected or a screen covers this one.
    final isVisible = TickerMode.valuesOf(context).enabled;
    ref.read(channelProvider.notifier).setVisible(isVisible: isVisible);
  }

  @override
  Widget build(BuildContext context) {
    final l10n = AppLocalizations.of(context);
    final channel = ref.watch(channelProvider);
    final notifier = ref.read(channelProvider.notifier);

    Future<bool> send(String text) async {
      final result = await notifier.send(text);
      if (result == SendResult.failed && context.mounted) {
        showAppSnackBar(context, l10n.chatSendError, status: AppStatus.error);
      }
      return result == SendResult.sent;
    }

    Future<void> delete(ChatMessage message) async {
      final ok = await showAppConfirmDialog(
        context,
        title: l10n.chatDeleteTitle,
        message: l10n.chatDeleteMessage,
        confirmLabel: l10n.chatDeleteConfirm,
        isDestructive: true,
      );
      if (!ok) return;
      final done = await notifier.delete(message.id);
      if (!done && context.mounted) {
        showAppSnackBar(context, l10n.chatDeleteError, status: AppStatus.error);
      }
    }

    final muted = channel.value?.isMuted ?? false;
    return Scaffold(
      appBar: AppTopBar(
        title: l10n.chatGeneralTitle,
        actions: [
          AppIconButton(
            label: muted ? l10n.chatUnmute : l10n.chatMute,
            icon: muted ? Symbols.notifications_off : Symbols.notifications,
            onPressed: channel.hasValue
                ? () async {
                    final ok = await notifier.toggleMute();
                    if (!ok && context.mounted) {
                      showAppSnackBar(
                        context,
                        l10n.chatMuteError,
                        status: AppStatus.error,
                      );
                    }
                  }
                : null,
          ),
        ],
      ),
      body: switch (channel) {
        AsyncData(:final value) => Column(
          children: [
            Expanded(
              child: value.messages.isEmpty
                  ? AppStateView.empty(
                      icon: Symbols.forum,
                      title: l10n.chatEmptyTitle,
                      message: l10n.chatEmptyMessage,
                    )
                  // Newest at the bottom: the list starts at its end.
                  : RefreshIndicator(
                      onRefresh: notifier.refresh,
                      child: ListView(
                        reverse: true,
                        physics: const AlwaysScrollableScrollPhysics(),
                        padding: const EdgeInsetsDirectional.symmetric(
                          vertical: AppSpacing.md,
                        ),
                        children: [
                          for (final m in value.messages.reversed)
                            MessageBubble(
                              message: m,
                              onDelete: m.isMine ? () => delete(m) : null,
                              onReport: m.isMine
                                  ? null
                                  : () => context.push(
                                      AppRoutes.reportContent(
                                        type: 'message',
                                        targetId: m.id,
                                      ),
                                    ),
                            ),
                          if (value.nextCursor != null)
                            Padding(
                              padding: const EdgeInsetsDirectional.all(
                                AppSpacing.md,
                              ),
                              child: AppButton(
                                label: l10n.chatLoadOlder,
                                variant: AppButtonVariant.secondary,
                                isLoading: value.isLoadingOlder,
                                onPressed: () async {
                                  final ok = await notifier.loadOlder();
                                  if (!ok && context.mounted) {
                                    showAppSnackBar(
                                      context,
                                      l10n.chatLoadOlderError,
                                      status: AppStatus.error,
                                    );
                                  }
                                },
                              ),
                            ),
                        ],
                      ),
                    ),
            ),
            Composer(onSend: send),
          ],
        ),
        AsyncError() => AppStateView.error(
          onRetry: () => ref.invalidate(channelProvider),
        ),
        _ => const Column(
          children: [
            AppSkeletonListTile(),
            AppSkeletonListTile(),
            AppSkeletonListTile(),
          ],
        ),
      },
    );
  }
}
