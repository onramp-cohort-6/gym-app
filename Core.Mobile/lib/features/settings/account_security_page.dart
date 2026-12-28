import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:gymhive/features/settings/sections/password_form.dart';
import 'package:gymhive/features/settings/sections/sessions_list.dart';
import 'package:gymhive/features/settings/settings_models.dart';
import 'package:gymhive/features/settings/settings_providers.dart';
import 'package:gymhive/features/settings/settings_validators.dart';
import 'package:gymhive/kit/kit.dart';
import 'package:gymhive/l10n/generated/app_localizations.dart';
import 'package:material_symbols_icons/symbols.dart';
import 'package:material_ui/material_ui.dart';

/// The global GYMHIVE account: email, password, signed-in devices, sign out.
class AccountSecurityPage extends ConsumerWidget {
  const AccountSecurityPage({super.key});

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final l10n = AppLocalizations.of(context);
    final textTheme = Theme.of(context).textTheme;
    if (!ref.watch(settingsAvailableProvider)) {
      return Scaffold(
        appBar: AppTopBar(title: l10n.screenAccountSecurity),
        body: const AppStateView.comingSoon(),
      );
    }
    final account = ref.watch(accountProvider);
    final sessions = ref.watch(sessionsProvider);
    final password = ref.watch(changePasswordProvider);

    ref.listen(changePasswordProvider, (_, next) {
      if (next == PasswordStatus.saved) {
        showAppSnackBar(
          context,
          l10n.passwordChanged,
          status: AppStatus.success,
        );
      } else if (next == PasswordStatus.failure) {
        showAppSnackBar(context, l10n.passwordError, status: AppStatus.error);
      } else if (next == PasswordStatus.offline) {
        showAppSnackBar(context, l10n.offlineMessage, status: AppStatus.error);
      }
    });

    Future<void> revoke(SessionInfo session) async {
      final ok = await showAppConfirmDialog(
        context,
        title: l10n.sessionRevokeTitle,
        message: l10n.sessionRevokeMessage(deviceName(l10n, session.userAgent)),
        confirmLabel: l10n.sessionRevoke,
        isDestructive: true,
      );
      if (!ok || !context.mounted) return;
      final done = await revokeSession(ref, session.sessionId);
      if (!context.mounted) return;
      showAppSnackBar(
        context,
        done ? l10n.sessionRevoked : l10n.sessionRevokeError,
        status: done ? AppStatus.success : AppStatus.error,
      );
    }

    Future<void> confirmSignOut() async {
      final ok = await showAppConfirmDialog(
        context,
        title: l10n.signOutTitle,
        message: l10n.signOutMessage,
        confirmLabel: l10n.signOut,
        isDestructive: true,
      );
      if (ok) await signOut(ref);
    }

    return Scaffold(
      appBar: AppTopBar(title: l10n.screenAccountSecurity),
      body: SafeArea(
        top: false,
        child: ListView(
          padding: const EdgeInsetsDirectional.all(AppSpacing.lg),
          children: [
            Text(l10n.accountGlobalTitle, style: textTheme.titleMedium),
            const SizedBox(height: AppSpacing.sm),
            switch (account) {
              AsyncData(:final value) => AppCard(
                child: Column(
                  children: [
                    if (value.name.isNotEmpty)
                      AppListTile(
                        title: l10n.accountName,
                        subtitle: value.name,
                      ),
                    if (value.email.isNotEmpty)
                      AppListTile(
                        title: l10n.accountEmail,
                        subtitle: value.email,
                      ),
                  ],
                ),
              ),
              AsyncError() => AppStateView.error(
                isCompact: true,
                onRetry: () => ref.invalidate(accountProvider),
              ),
              _ => const AppSkeletonCard(),
            },
            const SizedBox(height: AppSpacing.xl),
            Text(l10n.passwordTitle, style: textTheme.titleMedium),
            const SizedBox(height: AppSpacing.sm),
            PasswordForm(
              isSaving: password == PasswordStatus.saving,
              currentPasswordError: password == PasswordStatus.wrongCurrent
                  ? l10n.passwordWrongCurrent
                  : null,
              newPasswordError: password == PasswordStatus.refused
                  ? passwordRulesText(
                      l10n,
                      ref.read(changePasswordProvider.notifier).brokenRules,
                    )
                  : null,
              onSubmit: (current, next) => ref
                  .read(changePasswordProvider.notifier)
                  .change(current, next),
            ),
            const SizedBox(height: AppSpacing.xl),
            Text(l10n.sessionsTitle, style: textTheme.titleMedium),
            const SizedBox(height: AppSpacing.sm),
            switch (sessions) {
              AsyncData(:final value) when value.isEmpty => AppStateView.empty(
                isCompact: true,
                icon: Symbols.devices,
                title: l10n.sessionsEmpty,
              ),
              AsyncData(:final value) => SessionsList(
                sessions: value,
                onRevoke: revoke,
              ),
              AsyncError() => AppStateView.error(
                isCompact: true,
                onRetry: () => ref.invalidate(sessionsProvider),
              ),
              _ => const Column(
                children: [AppSkeletonListTile(), AppSkeletonListTile()],
              ),
            },
            const SizedBox(height: AppSpacing.xl),
            AppButton(
              label: l10n.signOut,
              icon: Symbols.power_settings_new,
              variant: AppButtonVariant.secondary,
              onPressed: confirmSignOut,
            ),
          ],
        ),
      ),
    );
  }
}
