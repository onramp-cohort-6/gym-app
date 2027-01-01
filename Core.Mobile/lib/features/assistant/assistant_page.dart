import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:go_router/go_router.dart';
import 'package:gymhive/app/router.dart';
import 'package:gymhive/features/assistant/assistant_models.dart';
import 'package:gymhive/features/assistant/assistant_providers.dart';
import 'package:gymhive/features/assistant/sections/answer_view.dart';
import 'package:gymhive/features/assistant/sections/question_box.dart';
import 'package:gymhive/kit/kit.dart';
import 'package:gymhive/l10n/generated/app_localizations.dart';
import 'package:material_symbols_icons/symbols.dart';
import 'package:material_ui/material_ui.dart';

/// Ask the gym assistant. Answers come from the gym's own documents and show
/// numbered sources; when it is not sure, the member can ask staff.
class AssistantPage extends ConsumerWidget {
  const AssistantPage({this.conversationId, super.key});

  /// Null starts a new conversation.
  final String? conversationId;

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final l10n = AppLocalizations.of(context);
    final provider = assistantChatProvider(conversationId);
    final chat = ref.watch(provider);
    final notifier = ref.read(provider.notifier);
    final id = chat.conversationId;
    final canAskStaff = ref.watch(assistantEscalationAvailableProvider);

    String suggestion(String key) => switch (key) {
      'hours' => l10n.assistantSuggestHours,
      'points' => l10n.assistantSuggestPoints,
      'cancellation' => l10n.assistantSuggestCancellation,
      _ => l10n.assistantSuggestTraining,
    };

    final isEmpty =
        chat.messages.isEmpty && !chat.isAsking && chat.failedQuestion == null;
    return Scaffold(
      appBar: AppTopBar(title: l10n.screenAiAssistant),
      body: Column(
        children: [
          Expanded(
            child: isEmpty
                ? ListView(
                    padding: const EdgeInsetsDirectional.all(AppSpacing.lg),
                    children: [
                      Icon(
                        Symbols.support_agent,
                        size: AppSizes.iconLg,
                        color: AppColors.accent,
                      ),
                      const SizedBox(height: AppSpacing.sm),
                      Text(
                        l10n.assistantIntro,
                        style: Theme.of(context).textTheme.bodyMedium,
                      ),
                      const SizedBox(height: AppSpacing.lg),
                      Text(
                        l10n.assistantSuggested,
                        style: Theme.of(context).textTheme.titleMedium,
                      ),
                      for (final key in suggestedQuestionKeys)
                        AppListTile(
                          title: suggestion(key),
                          trailing: const Icon(Symbols.north_east),
                          onTap: () => notifier.ask(suggestion(key)),
                        ),
                    ],
                  )
                : ListView(
                    reverse: true,
                    padding: const EdgeInsetsDirectional.symmetric(
                      vertical: AppSpacing.md,
                    ),
                    children: [
                      if (chat.failedQuestion != null)
                        Padding(
                          padding: const EdgeInsetsDirectional.symmetric(
                            horizontal: AppSpacing.lg,
                          ),
                          child: Column(
                            children: [
                              AppBanner(
                                message: _failureMessage(
                                  l10n,
                                  chat.failure ?? AssistantFailure.offline,
                                ),
                                status: AppStatus.error,
                              ),
                              if (chat.failure?.canRetry ?? true) ...[
                                const SizedBox(height: AppSpacing.sm),
                                AppButton(
                                  label: l10n.assistantRetry,
                                  variant: AppButtonVariant.secondary,
                                  onPressed: notifier.retry,
                                ),
                              ],
                            ],
                          ),
                        ),
                      if (chat.isAsking)
                        Padding(
                          padding: const EdgeInsetsDirectional.all(
                            AppSpacing.lg,
                          ),
                          child: Text(
                            l10n.assistantChecking,
                            style: Theme.of(context).textTheme.bodyMedium!
                                .copyWith(color: AppColors.onSurfaceVariant),
                          ),
                        ),
                      for (final m in chat.messages.reversed)
                        AnswerView(
                          message: m,
                          onOpenSource: () => id == null
                              ? null
                              : context.push(
                                  AppRoutes.assistantSources(
                                    id,
                                    messageId: m.id,
                                  ),
                                ),
                          // The contract's `messageId` is the member's question:
                          // the one this answer replies to.
                          onAskStaff: !canAskStaff
                              ? null
                              : () {
                                  final question = _questionBefore(
                                    chat.messages,
                                    m,
                                  );
                                  if (id == null || question == null) return;
                                  context.push(
                                    AppRoutes.assistantEscalation(
                                      id,
                                      messageId: question.id,
                                    ),
                                  );
                                },
                        ),
                    ],
                  ),
          ),
          QuestionBox(onAsk: notifier.ask, isBusy: chat.isAsking),
        ],
      ),
    );
  }
}

String _failureMessage(AppLocalizations l10n, AssistantFailure failure) =>
    switch (failure) {
      AssistantFailure.rateLimited => l10n.assistantErrorRateLimited,
      AssistantFailure.budgetExceeded => l10n.assistantErrorBudget,
      AssistantFailure.unavailable => l10n.assistantErrorUnavailable,
      AssistantFailure.offline => l10n.assistantError,
    };

/// The member's question [answer] replies to: the user message just before it.
AssistantMessage? _questionBefore(
  List<AssistantMessage> messages,
  AssistantMessage answer,
) {
  final at = messages.indexOf(answer);
  for (var i = at - 1; i >= 0; i--) {
    if (messages[i].role == AssistantRole.user) return messages[i];
  }
  return null;
}
