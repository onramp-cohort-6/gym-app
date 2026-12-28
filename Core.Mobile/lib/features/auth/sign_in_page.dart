import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:go_router/go_router.dart';
import 'package:gymhive/app/router.dart';
import 'package:gymhive/features/auth/auth_models.dart';
import 'package:gymhive/features/auth/auth_providers.dart';
import 'package:gymhive/features/auth/sections/auth_layout.dart';
import 'package:gymhive/features/auth/sections/sign_in_form.dart';
import 'package:gymhive/kit/kit.dart';
import 'package:gymhive/l10n/generated/app_localizations.dart';
import 'package:material_symbols_icons/symbols.dart';
import 'package:material_ui/material_ui.dart';

class SignInPage extends ConsumerWidget {
  const SignInPage({super.key});

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final l10n = AppLocalizations.of(context);
    final state = ref.watch(signInProvider);
    return AuthLayout(
      title: l10n.screenSignIn,
      subtitle: l10n.signInSubtitle,
      children: [
        if (state.failure != null) ...[
          AppBanner(
            message: authFailureMessage(l10n, state.failure!),
            status: AppStatus.error,
          ),
          const SizedBox(height: AppSpacing.lg),
        ],
        SignInForm(
          isLoading: state.isLoading,
          onSubmit: (identifier, password) => ref
              .read(signInProvider.notifier)
              .submit(
                SignInRequest(identifier: identifier, password: password),
              ),
          onForgotPassword: () => context.push(AppRoutes.forgotPassword),
        ),
        const SizedBox(height: AppSpacing.lg),
        AppButton(
          label: l10n.screenBrowseGyms,
          icon: Symbols.search,
          variant: AppButtonVariant.secondary,
          onPressed: () => context.push(AppRoutes.directory),
        ),
        const SizedBox(height: AppSpacing.xl),
        Wrap(
          alignment: WrapAlignment.center,
          crossAxisAlignment: WrapCrossAlignment.center,
          children: [
            Text(l10n.signInNewHere),
            TextButton(
              onPressed: () => context.pushReplacement(AppRoutes.signUp),
              child: Text(l10n.authCreateAccount),
            ),
          ],
        ),
      ],
    );
  }
}
