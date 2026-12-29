import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:gymhive/features/assistant/assistant_providers.dart';
import 'package:gymhive/kit/kit.dart';
import 'package:gymhive/l10n/generated/app_localizations.dart';
import 'package:material_symbols_icons/symbols.dart';
import 'package:material_ui/material_ui.dart';

/// The documents behind one answer: number, title, kind and the passage used.
class SourcesPage extends ConsumerWidget {
  const SourcesPage({
    required this.conversationId,
    required this.messageId,
    super.key,
  });

  final String conversationId;
  final String? messageId;

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final l10n = AppLocalizations.of(context);
    final textTheme = Theme.of(context).textTheme;
    if (!ref.watch(assistantAvailableProvider)) {
      return Scaffold(
        appBar: AppTopBar(title: l10n.screenSourceCitations),
        body: const AppStateView.comingSoon(),
      );
    }
    final conversation = ref.watch(
      assistantConversationProvider(conversationId),
    );
    return Scaffold(
      appBar: AppTopBar(title: l10n.screenSourceCitations),
      body: switch (conversation) {
        AsyncData(:final value) => () {
          final message = value.messages
              .where((m) => m.id == messageId)
              .firstOrNull;
          final citations = message?.citations ?? const [];
          if (citations.isEmpty) {
            return AppStateView.empty(
              icon: Symbols.description,
              title: l10n.sourcesEmptyTitle,
              message: l10n.sourcesEmptyMessage,
            );
          }
          return ListView(
            padding: const EdgeInsetsDirectional.all(AppSpacing.lg),
            children: [
              for (final c in citations)
                Padding(
                  padding: const EdgeInsetsDirectional.only(
                    bottom: AppSpacing.md,
                  ),
                  child: AppCard(
                    child: Column(
                      crossAxisAlignment: CrossAxisAlignment.start,
                      children: [
                        Row(
                          children: [
                            Text('[${c.rank}]', style: textTheme.titleMedium),
                            const SizedBox(width: AppSpacing.sm),
                            Expanded(
                              child: Text(
                                c.title,
                                style: textTheme.titleMedium,
                              ),
                            ),
                            AppStatusBadge(
                              label: c.kind,
                              status: AppStatus.neutral,
                            ),
                          ],
                        ),
                        const SizedBox(height: AppSpacing.sm),
                        Text(
                          c.excerpt,
                          style: textTheme.bodyMedium!.copyWith(
                            color: AppColors.onSurfaceVariant,
                          ),
                        ),
                      ],
                    ),
                  ),
                ),
            ],
          );
        }(),
        AsyncError() => AppStateView.error(
          onRetry: () =>
              ref.invalidate(assistantConversationProvider(conversationId)),
        ),
        _ => const Column(children: [AppSkeletonCard(), AppSkeletonCard()]),
      },
    );
  }
}
