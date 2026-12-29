import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:go_router/go_router.dart';
import 'package:gymhive/app/router.dart';
import 'package:gymhive/features/auth/auth_providers.dart';
import 'package:gymhive/features/auth/sections/auth_layout.dart';
import 'package:gymhive/features/auth/sections/sign_up_form.dart';
import 'package:gymhive/kit/kit.dart';
import 'package:gymhive/l10n/generated/app_localizations.dart';
import 'package:material_ui/material_ui.dart';

class SignUpPage extends ConsumerWidget {
  const SignUpPage({super.key});

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final l10n = AppLocalizations.of(context);
    final state = ref.watch(signUpProvider);
    return AuthLayout(
      title: l10n.screenCreateAccount,
      subtitle: l10n.createAccountSubtitle,
      children: [
        if (state.failure != null) ...[
          AppBanner(
            message: authFailureMessage(
              l10n,
              state.failure!,
              state.passwordRules,
            ),
            status: AppStatus.error,
          ),
          const SizedBox(height: AppSpacing.lg),
        ],
        SignUpForm(
          isLoading: state.isLoading,
          onSubmit: (request) =>
              ref.read(signUpProvider.notifier).submit(request),
        ),
        const SizedBox(height: AppSpacing.xl),
        Wrap(
          alignment: WrapAlignment.center,
          crossAxisAlignment: WrapCrossAlignment.center,
          children: [
            Text(l10n.createAccountHaveAccount),
            TextButton(
              onPressed: () => context.pushReplacement(AppRoutes.signIn),
              child: Text(l10n.authSignIn),
            ),
          ],
        ),
      ],
    );
  }
}
