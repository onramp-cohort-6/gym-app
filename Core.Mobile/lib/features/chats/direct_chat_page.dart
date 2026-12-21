import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:go_router/go_router.dart';
import 'package:gymhive/app/feature_switches.dart';
import 'package:gymhive/app/router.dart';
import 'package:gymhive/features/chats/channel_providers.dart';
import 'package:gymhive/features/chats/chats_models.dart';
import 'package:gymhive/features/chats/direct_chat_providers.dart';
import 'package:gymhive/features/chats/sections/composer.dart';
import 'package:gymhive/features/chats/sections/direct_chat_messages.dart';
import 'package:gymhive/infrastructure/api/chat_api.dart';
import 'package:gymhive/kit/kit.dart';
import 'package:gymhive/l10n/generated/app_localizations.dart';
import 'package:material_symbols_icons/symbols.dart';
import 'package:material_ui/material_ui.dart';

/// Messages between two partners (design 28).
class DirectChatPage extends ConsumerWidget {
  const DirectChatPage({required this.conversationId, super.key});

  final String conversationId;

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final l10n = AppLocalizations.of(context);
    final switches = ref.watch(featureSwitchesProvider);
    if (!switches.isEnabled(FeatureKeys.chat)) {
      return Scaffold(
        appBar: AppTopBar(title: l10n.screenDirectChat),
        body: const AppStateView.comingSoon(),
      );
    }
    final provider = directChatProvider(conversationId);
    final chat = ref.watch(provider);
    final value = chat.value;
    void retry() => ref.invalidate(provider);

    void fail(String message) {
      if (context.mounted) {
        showAppSnackBar(context, message, status: AppStatus.error);
      }
    }

    Future<bool> send(String text) async {
      final result = await ref.read(provider.notifier).send(text);
      if (result == SendResult.failed) fail(l10n.chatSendError);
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
      if (!ok || !context.mounted) return;
      final done = await ref.read(provider.notifier).delete(message.id);
      if (!done) fail(l10n.chatDeleteError);
    }

    Future<void> openPartnership() async {
      final id = await ref.read(provider.notifier).partnershipId();
      if (!context.mounted) return;
      if (id == null) {
        fail(l10n.partnerRequestFailed);
      } else {
        await context.push(AppRoutes.partnership(id));
      }
    }

    final muted = value?.isMuted ?? false;
    final partnerId = value?.partnerId;
    return Scaffold(
      appBar: AppTopBar(
        title: value?.partnerName ?? l10n.screenDirectChat,
        actions: [
          if (partnerId != null)
            AppIconButton(
              label: l10n.partnersViewProfile,
              icon: Symbols.person,
              onPressed: () => context.push(AppRoutes.member(partnerId)),
            ),
          if (value != null && switches.isEnabled(FeatureKeys.trainTogether))
            AppIconButton(
              label: l10n.screenMyPartnership,
              icon: Symbols.group,
              onPressed: openPartnership,
            ),
          if (value != null)
            AppIconButton(
              label: muted ? l10n.chatDirectUnmute : l10n.chatDirectMute,
              icon: muted ? Symbols.notifications_off : Symbols.notifications,
              onPressed: () async {
                final ok = await ref.read(provider.notifier).toggleMute();
                if (!ok) fail(l10n.chatMuteError);
              },
            ),
        ],
      ),
      body: switch (chat) {
        AsyncData(:final value) => Column(
          children: [
            Expanded(
              child: DirectChatMessages(
                chat: value,
                onRefresh: () async {
                  ref.invalidate(provider);
                  // A failed read shows the error state.
                  await ref
                      .read(provider.future)
                      .then<void>((_) {}, onError: (Object _) {});
                },
                onLoadOlder: () async {
                  final ok = await ref.read(provider.notifier).loadOlder();
                  if (!ok) fail(l10n.chatLoadOlderError);
                },
                onDelete: delete,
                onReport: (message) => context.push(
                  AppRoutes.reportContent(
                    type: 'message',
                    targetId: message.id,
                  ),
                ),
              ),
            ),
            if (value.isReadOnly)
              SafeArea(
                top: false,
                child: Padding(
                  padding: const EdgeInsetsDirectional.all(AppSpacing.md),
                  child: AppBanner(message: l10n.chatReadOnly),
                ),
              )
            else
              Composer(onSend: send),
          ],
        ),
        AsyncError(:final error)
            when error is ApiException && error.isNotBuilt =>
          const AppStateView.comingSoon(),
        AsyncError(:final error)
            when error is ApiException &&
                error.code == 'Conversation.NotFound' =>
          AppStateView.empty(
            icon: Symbols.forum,
            title: l10n.chatNotFoundTitle,
            message: l10n.chatNotFoundMessage,
          ),
        AsyncError(:final error)
            when error is ApiException &&
                error.kind == ApiFailureKind.network =>
          AppStateView.offline(onRetry: retry),
        AsyncError() => AppStateView.error(onRetry: retry),
        _ => ListView(
          children: const [
            AppSkeletonListTile(),
            AppSkeletonListTile(),
            AppSkeletonListTile(),
          ],
        ),
      },
    );
  }
}
