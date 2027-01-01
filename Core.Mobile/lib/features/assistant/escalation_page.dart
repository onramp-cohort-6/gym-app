import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:gymhive/features/assistant/assistant_models.dart';
import 'package:gymhive/features/assistant/assistant_providers.dart';
import 'package:gymhive/kit/kit.dart';
import 'package:gymhive/l10n/generated/app_localizations.dart';
import 'package:intl/intl.dart';
import 'package:material_symbols_icons/symbols.dart';
import 'package:material_ui/material_ui.dart';

/// Send a question the assistant could not answer to the gym's staff, then
/// follow it: Awaiting, then Answered with the staff reply (or Closed).
class EscalationPage extends ConsumerStatefulWidget {
  const EscalationPage({
    required this.conversationId,
    required this.messageId,
    super.key,
  });

  final String conversationId;

  /// The member's question the tapped answer replies to.
  final String messageId;

  @override
  ConsumerState<EscalationPage> createState() => _EscalationPageState();
}

class _EscalationPageState extends ConsumerState<EscalationPage> {
  bool _isSending = false;

  EscalationTarget get _target =>
      (conversationId: widget.conversationId, messageId: widget.messageId);

  Future<void> _send() async {
    final l10n = AppLocalizations.of(context);
    setState(() => _isSending = true);
    final ok = await sendToStaff(ref, _target);
    if (!mounted) return;
    setState(() => _isSending = false);
    if (!ok) {
      showAppSnackBar(
        context,
        l10n.escalationSendError,
        status: AppStatus.error,
      );
    }
  }

  @override
  Widget build(BuildContext context) {
    final l10n = AppLocalizations.of(context);
    final textTheme = Theme.of(context).textTheme;
    if (!ref.watch(assistantEscalationAvailableProvider)) {
      return Scaffold(
        appBar: AppTopBar(title: l10n.screenStaffEscalation),
        body: const AppStateView.comingSoon(),
      );
    }
    final target = _target;
    final request = ref.watch(escalationProvider(target));
    final question = ref.watch(escalationQuestionProvider(target));

    Widget quote(String text) => AppCard(
      child: Column(
        crossAxisAlignment: CrossAxisAlignment.start,
        children: [
          Text(l10n.escalationYourQuestion, style: textTheme.labelMedium),
          const SizedBox(height: AppSpacing.xs),
          Text(text, style: textTheme.bodyMedium),
        ],
      ),
    );

    Widget body() {
      if (request.hasError || (request.isLoading && !request.hasValue)) {
        return request.hasError
            ? AppStateView.error(
                onRetry: () => ref.invalidate(escalationProvider(target)),
              )
            : const Column(children: [AppSkeletonCard(), AppSkeletonCard()]);
      }
      final e = request.value;
      if (e == null) {
        // Nothing sent yet: show the question and the send button.
        return switch (question) {
          AsyncData(:final value) => ListView(
            padding: const EdgeInsetsDirectional.all(AppSpacing.lg),
            children: [
              Text(l10n.escalationIntro, style: textTheme.bodyMedium),
              const SizedBox(height: AppSpacing.lg),
              quote(value),
              const SizedBox(height: AppSpacing.lg),
              AppButton(
                label: l10n.escalationSend,
                icon: Symbols.send,
                isLoading: _isSending,
                onPressed: _send,
              ),
            ],
          ),
          AsyncError() => AppStateView.error(
            onRetry: () => ref.invalidate(escalationQuestionProvider(target)),
          ),
          _ => const Column(children: [AppSkeletonCard()]),
        };
      }
      final language = Localizations.localeOf(context).languageCode;
      return ListView(
        padding: const EdgeInsetsDirectional.all(AppSpacing.lg),
        children: [
          quote(e.question),
          const SizedBox(height: AppSpacing.lg),
          switch (e.status) {
            EscalationStatus.open => AppBanner(
              message: l10n.escalationAwaiting,
              status: AppStatus.warning,
            ),
            EscalationStatus.closed => AppBanner(
              message: l10n.escalationClosed,
              status: AppStatus.neutral,
            ),
            EscalationStatus.answered => AppCard(
              child: Column(
                crossAxisAlignment: CrossAxisAlignment.start,
                children: [
                  AppStatusBadge(
                    label: l10n.escalationAnswered,
                    status: AppStatus.success,
                  ),
                  const SizedBox(height: AppSpacing.sm),
                  Text(
                    l10n.escalationFromStaff(
                      e.staffName ?? l10n.escalationStaffFallback,
                    ),
                    style: textTheme.labelMedium,
                  ),
                  const SizedBox(height: AppSpacing.xs),
                  Text(e.reply ?? '', style: textTheme.bodyMedium),
                  if (e.answeredAt != null) ...[
                    const SizedBox(height: AppSpacing.xs),
                    Text(
                      DateFormat.yMMMd(language).add_jm().format(e.answeredAt!),
                      style: textTheme.labelSmall,
                    ),
                  ],
                ],
              ),
            ),
          },
          if (e.status == EscalationStatus.open) ...[
            const SizedBox(height: AppSpacing.lg),
            AppButton(
              label: l10n.escalationCheck,
              icon: Symbols.refresh,
              variant: AppButtonVariant.secondary,
              onPressed: () => ref.invalidate(escalationProvider(target)),
            ),
          ],
        ],
      );
    }

    return Scaffold(
      appBar: AppTopBar(title: l10n.screenStaffEscalation),
      body: SafeArea(top: false, child: body()),
    );
  }
}
