import 'package:flutter/services.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:go_router/go_router.dart';
import 'package:gymhive/app/router.dart';
import 'package:gymhive/features/report/report_models.dart';
import 'package:gymhive/features/report/report_providers.dart';
import 'package:gymhive/kit/kit.dart';
import 'package:gymhive/l10n/generated/app_localizations.dart';
import 'package:material_symbols_icons/symbols.dart';
import 'package:material_ui/material_ui.dart';

/// Report a post, reel, story, comment or message. Returns to where the
/// member was when done.
class ReportPage extends ConsumerStatefulWidget {
  const ReportPage({required this.type, required this.targetId, super.key});

  /// `post`, `reel`, `story`, `comment` or `message`.
  final String? type;
  final String targetId;

  @override
  ConsumerState<ReportPage> createState() => _ReportPageState();
}

class _ReportPageState extends ConsumerState<ReportPage> {
  final _details = TextEditingController();

  @override
  void dispose() {
    _details.dispose();
    super.dispose();
  }

  /// Back to where the member was; Home when the page was opened by a link.
  void _leave(BuildContext context) =>
      context.canPop() ? context.pop() : context.go(AppRoutes.home);

  @override
  Widget build(BuildContext context) {
    final l10n = AppLocalizations.of(context);
    final textTheme = Theme.of(context).textTheme;
    if (!ref.watch(reportAvailableProvider)) {
      return Scaffold(
        appBar: AppTopBar(title: l10n.screenReport),
        body: const AppStateView.comingSoon(),
      );
    }
    final target = reportTargetOf(widget.type);
    final state = ref.watch(reportProvider);

    ref.listen(reportProvider, (_, next) {
      if (next.outcome == ReportOutcome.submitted && context.mounted) {
        showAppSnackBar(
          context,
          l10n.reportSubmitted,
          status: AppStatus.success,
        );
        _leave(context);
      }
    });

    if (target == null) {
      return Scaffold(
        appBar: AppTopBar(title: l10n.screenReport),
        body: AppStateView.empty(
          icon: Symbols.flag,
          title: l10n.reportUnknownTitle,
          message: l10n.reportUnknownMessage,
        ),
      );
    }

    String label(ReportReason r) => switch (r) {
      ReportReason.spam => l10n.reportReasonSpam,
      ReportReason.harassment => l10n.reportReasonHarassment,
      ReportReason.inappropriate => l10n.reportReasonInappropriate,
      ReportReason.other => l10n.reportReasonOther,
    };

    return Scaffold(
      appBar: AppTopBar(title: l10n.screenReport),
      body: SafeArea(
        top: false,
        child: ListView(
          padding: const EdgeInsetsDirectional.all(AppSpacing.lg),
          children: [
            Text(
              switch (target) {
                ReportTarget.post => l10n.reportIntroPost,
                ReportTarget.comment => l10n.reportIntroComment,
                ReportTarget.message => l10n.reportIntroMessage,
              },
              style: textTheme.bodyMedium!.copyWith(
                color: AppColors.onSurfaceVariant,
              ),
            ),
            const SizedBox(height: AppSpacing.lg),
            Text(l10n.reportWhy, style: textTheme.titleMedium),
            for (final reason in ReportReason.values)
              Semantics(
                selected: state.reason == reason,
                child: AppListTile(
                  title: label(reason),
                  trailing: Icon(
                    state.reason == reason
                        ? Symbols.check_circle
                        : Symbols.radio_button_unchecked,
                    color: state.reason == reason
                        ? AppColors.accent
                        : AppColors.onSurfaceVariant,
                  ),
                  onTap: () => ref.read(reportProvider.notifier).select(reason),
                ),
              ),
            const SizedBox(height: AppSpacing.md),
            AppTextField(
              label: l10n.reportDetails,
              controller: _details,
              maxLines: 4,
              inputFormatters: [
                LengthLimitingTextInputFormatter(reportDetailsMaxLength),
              ],
            ),
            if (state.outcome == ReportOutcome.alreadyReported) ...[
              const SizedBox(height: AppSpacing.md),
              AppBanner(message: l10n.reportAlready, status: AppStatus.neutral),
            ],
            if (state.outcome == ReportOutcome.failed) ...[
              const SizedBox(height: AppSpacing.md),
              AppBanner(message: l10n.reportError, status: AppStatus.error),
            ],
            const SizedBox(height: AppSpacing.lg),
            AppButton(
              label: l10n.reportSubmit,
              isLoading: state.isSending,
              onPressed: state.reason == null
                  ? null
                  : () => ref
                        .read(reportProvider.notifier)
                        .submit(
                          target: target,
                          targetId: widget.targetId,
                          details: _details.text,
                        ),
            ),
            const SizedBox(height: AppSpacing.sm),
            AppButton(
              label: l10n.cancel,
              variant: AppButtonVariant.secondary,
              onPressed: () => _leave(context),
            ),
          ],
        ),
      ),
    );
  }
}
