import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:go_router/go_router.dart';
import 'package:gymhive/app/router.dart';
import 'package:gymhive/features/auth/auth_providers.dart';
import 'package:gymhive/features/auth/sections/auth_layout.dart';
import 'package:gymhive/features/auth/sections/forgot_password_form.dart';
import 'package:gymhive/kit/kit.dart';
import 'package:gymhive/l10n/generated/app_localizations.dart';
import 'package:material_symbols_icons/symbols.dart';
import 'package:material_ui/material_ui.dart';

class ForgotPasswordPage extends ConsumerWidget {
  const ForgotPasswordPage({super.key});

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final l10n = AppLocalizations.of(context);
    final available = ref.watch(selfServiceAuthAvailableProvider);
    final state = ref.watch(forgotPasswordProvider);
    final notifier = ref.read(forgotPasswordProvider.notifier);

    if (!available) {
      return AuthLayout(
        title: l10n.screenForgotPassword,
        subtitle: l10n.forgotSubtitle,
        children: [AuthComingSoon(onBack: () => context.pop())],
      );
    }

    if (state.status == ActionStatus.success) {
      final email = state.sentTo!;
      return AuthLayout(
        title: l10n.screenForgotPassword,
        subtitle: l10n.forgotCheckInbox,
        children: [
          const Icon(
            Symbols.mark_email_read,
            size: AppSizes.iconLg,
            color: AppColors.accent,
          ),
          const SizedBox(height: AppSpacing.lg),
          Text(
            l10n.forgotSentMessage(email),
            textAlign: TextAlign.center,
            style: Theme.of(context).textTheme.bodyLarge,
          ),
          const SizedBox(height: AppSpacing.xl),
          Text(
            l10n.forgotDidntReceive,
            textAlign: TextAlign.center,
            style: Theme.of(context).textTheme.bodyMedium,
          ),
          const SizedBox(height: AppSpacing.sm),
          AppButton(
            label: l10n.forgotResend,
            variant: AppButtonVariant.secondary,
            onPressed: () async {
              await notifier.submit(email);
              if (context.mounted) {
                showAppSnackBar(
                  context,
                  l10n.forgotResent,
                  status: AppStatus.success,
                );
              }
            },
          ),
          const SizedBox(height: AppSpacing.sm),
          AppButton(
            label: l10n.forgotBackToSignIn,
            onPressed: () => context.go(AppRoutes.signIn),
          ),
        ],
      );
    }

    return AuthLayout(
      title: l10n.screenForgotPassword,
      subtitle: l10n.forgotSubtitle,
      children: [
        if (state.failure != null) ...[
          AppBanner(
            message: authFailureMessage(l10n, state.failure!),
            status: AppStatus.error,
          ),
          const SizedBox(height: AppSpacing.lg),
        ],
        ForgotPasswordForm(
          isLoading: state.isLoading,
          onSubmit: notifier.submit,
        ),
      ],
    );
  }
}
