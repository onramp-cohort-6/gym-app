import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:go_router/go_router.dart';
import 'package:gymhive/app/router.dart';
import 'package:gymhive/features/auth/auth_providers.dart';
import 'package:gymhive/features/auth/sections/auth_layout.dart';
import 'package:gymhive/features/auth/sections/forgot_password_form.dart';
import 'package:gymhive/features/auth/sections/reset_password_form.dart';
import 'package:gymhive/kit/kit.dart';
import 'package:gymhive/l10n/generated/app_localizations.dart';
import 'package:material_symbols_icons/symbols.dart';
import 'package:material_ui/material_ui.dart';

class ForgotPasswordPage extends ConsumerWidget {
  const ForgotPasswordPage({super.key});

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final l10n = AppLocalizations.of(context);
    final textTheme = Theme.of(context).textTheme;
    final state = ref.watch(forgotPasswordProvider);
    final notifier = ref.read(forgotPasswordProvider.notifier);
    final banner = state.failure == null
        ? const <Widget>[]
        : [
            AppBanner(
              message: authFailureMessage(
                l10n,
                state.failure!,
                state.passwordRules,
              ),
              status: AppStatus.error,
            ),
            const SizedBox(height: AppSpacing.lg),
          ];

    return AuthLayout(
      title: l10n.screenForgotPassword,
      subtitle: switch (state.step) {
        ResetStep.email => l10n.forgotSubtitle,
        ResetStep.code => l10n.forgotCheckInbox,
        ResetStep.done => l10n.resetDoneTitle,
      },
      children: switch (state.step) {
        ResetStep.email => [
          ...banner,
          ForgotPasswordForm(
            isLoading: state.isLoading,
            onSubmit: notifier.sendCode,
          ),
        ],
        ResetStep.code => [
          Text(l10n.forgotSentMessage(state.email), style: textTheme.bodyLarge),
          const SizedBox(height: AppSpacing.lg),
          ...banner,
          ResetPasswordForm(
            isLoading: state.isLoading,
            onSubmit: (code, password) =>
                notifier.reset(code: code, newPassword: password),
          ),
          const SizedBox(height: AppSpacing.xl),
          Text(
            l10n.forgotDidntReceive,
            textAlign: TextAlign.center,
            style: textTheme.bodyMedium,
          ),
          TextButton(
            onPressed: state.isLoading
                ? null
                : () async {
                    final sent = await notifier.sendCode(state.email);
                    if (sent && context.mounted) {
                      showAppSnackBar(
                        context,
                        l10n.forgotResent,
                        status: AppStatus.success,
                      );
                    }
                  },
            child: Text(l10n.forgotResend),
          ),
          TextButton(
            onPressed: state.isLoading ? null : notifier.changeEmail,
            child: Text(l10n.forgotChangeEmail),
          ),
        ],
        ResetStep.done => [
          const Icon(
            Symbols.check_circle,
            size: AppSizes.iconLg,
            color: AppColors.accent,
          ),
          const SizedBox(height: AppSpacing.lg),
          Text(
            l10n.resetDoneMessage,
            textAlign: TextAlign.center,
            style: textTheme.bodyLarge,
          ),
          const SizedBox(height: AppSpacing.xl),
          AppButton(
            label: l10n.forgotBackToSignIn,
            onPressed: () => context.go(AppRoutes.signIn),
          ),
        ],
      },
    );
  }
}
