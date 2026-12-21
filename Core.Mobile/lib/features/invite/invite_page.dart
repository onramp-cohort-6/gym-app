import 'package:flutter/services.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:gymhive/features/invite/invite_models.dart';
import 'package:gymhive/features/invite/invite_providers.dart';
import 'package:gymhive/kit/kit.dart';
import 'package:gymhive/l10n/generated/app_localizations.dart';
import 'package:material_symbols_icons/symbols.dart';
import 'package:material_ui/material_ui.dart';

/// The member's own invite code, to copy and give to a friend.
class InvitePage extends ConsumerWidget {
  const InvitePage({super.key});

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final l10n = AppLocalizations.of(context);
    final code = ref.watch(myInviteCodeProvider);
    return Scaffold(
      appBar: AppTopBar(title: l10n.screenInviteCode),
      body: SafeArea(
        top: false,
        child: switch (code) {
          AsyncData(value: null) => AppStateView.empty(
            icon: Symbols.group_add,
            title: l10n.inviteUnavailableTitle,
            message: l10n.inviteUnavailableMessage,
          ),
          AsyncData(:final value?) => _CodeView(invite: value),
          AsyncError() => AppStateView.error(
            onRetry: () => ref.invalidate(myInviteCodeProvider),
          ),
          _ => const Column(children: [AppSkeletonCard(), AppSkeletonCard()]),
        },
      ),
    );
  }
}

class _CodeView extends StatelessWidget {
  const _CodeView({required this.invite});

  final InviteCode invite;

  Future<void> _copy(BuildContext context) async {
    final l10n = AppLocalizations.of(context);
    await Clipboard.setData(ClipboardData(text: invite.code));
    if (!context.mounted) return;
    showAppSnackBar(context, l10n.inviteCopied, status: AppStatus.success);
  }

  @override
  Widget build(BuildContext context) {
    final l10n = AppLocalizations.of(context);
    final textTheme = Theme.of(context).textTheme;
    return ListView(
      padding: const EdgeInsetsDirectional.all(AppSpacing.lg),
      children: [
        Text(l10n.inviteTitle(invite.gymName), style: textTheme.headlineSmall),
        const SizedBox(height: AppSpacing.sm),
        Text(l10n.inviteIntro),
        const SizedBox(height: AppSpacing.lg),
        AppCard(
          child: Column(
            children: [
              Text(l10n.inviteYourCode, style: textTheme.labelMedium),
              const SizedBox(height: AppSpacing.sm),
              // The code is read as letters and digits, so keep it left to
              // right in both languages.
              Directionality(
                textDirection: TextDirection.ltr,
                child: SelectableText(
                  invite.code,
                  style: textTheme.displaySmall!.tabular,
                ),
              ),
              const SizedBox(height: AppSpacing.md),
              AppButton(
                label: l10n.inviteCopy,
                icon: Symbols.content_copy,
                onPressed: () => _copy(context),
              ),
            ],
          ),
        ),
        const SizedBox(height: AppSpacing.lg),
        AppBanner(message: l10n.inviteApproval),
        // l10n.invitePoints ("You earn points after your friend's first
        // check-in") stays in the ARB files but is not shown: referral points
        // deferred to T3, see #263.
      ],
    );
  }
}
