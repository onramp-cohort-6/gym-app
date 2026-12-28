import 'package:gymhive/app/password_rules.dart';
import 'package:gymhive/features/auth/auth_models.dart';
import 'package:gymhive/kit/kit.dart';
import 'package:gymhive/l10n/generated/app_localizations.dart';
import 'package:material_ui/material_ui.dart';

/// The shell of the pre-app pages: top bar, a scrolling column, safe areas.
class AuthLayout extends StatelessWidget {
  const AuthLayout({
    required this.title,
    required this.subtitle,
    required this.children,
    super.key,
  });

  final String title;
  final String subtitle;
  final List<Widget> children;

  @override
  Widget build(BuildContext context) {
    final textTheme = Theme.of(context).textTheme;
    return Scaffold(
      appBar: AppTopBar(title: title),
      body: SafeArea(
        top: false,
        child: SingleChildScrollView(
          padding: const EdgeInsetsDirectional.all(AppSpacing.lg),
          child: Column(
            crossAxisAlignment: CrossAxisAlignment.stretch,
            children: [
              Text(subtitle, style: textTheme.bodyMedium),
              const SizedBox(height: AppSpacing.xl),
              ...children,
            ],
          ),
        ),
      ),
    );
  }
}

/// The message under a failed form, in the failure's own words.
String authFailureMessage(
  AppLocalizations l10n,
  AuthFailure failure, [
  Set<PasswordRule> passwordRules = const {},
]) => switch (failure) {
  AuthFailure.invalidCredentials => l10n.authErrorInvalidCredentials,
  AuthFailure.emailTaken => l10n.authErrorEmailTaken,
  AuthFailure.usernameTaken => l10n.authErrorUsernameTaken,
  AuthFailure.usernameReserved => l10n.authErrorUsernameReserved,
  AuthFailure.usernameInvalid => l10n.authErrorUsernameInvalid,
  AuthFailure.weakPassword => passwordRulesText(l10n, passwordRules),
  AuthFailure.signUpClosed => l10n.authErrorSignUpClosed,
  AuthFailure.accountCreated => l10n.authErrorAccountCreated,
  AuthFailure.emailVerificationRequired => l10n.authErrorEmailVerification,
  AuthFailure.resetUnavailable => l10n.authErrorResetUnavailable,
  AuthFailure.tooManyRequests => l10n.authErrorTooMany,
  AuthFailure.network => l10n.authErrorNetwork,
  AuthFailure.twoFactorRequired => l10n.authErrorTwoFactor,
  AuthFailure.passwordChangeRequired => l10n.authErrorPasswordChange,
  AuthFailure.failed => l10n.authErrorFailed,
};

/// What forgot password shows until it calls the API (M1.1-M7): a notice and the way back. Makes no request.
class AuthComingSoon extends StatelessWidget {
  const AuthComingSoon({required this.onBack, super.key});

  final VoidCallback onBack;

  @override
  Widget build(BuildContext context) {
    final l10n = AppLocalizations.of(context);
    return Column(
      children: [
        AppStateView.comingSoon(message: l10n.authComingSoon),
        TextButton(onPressed: onBack, child: Text(l10n.forgotBackToSignIn)),
      ],
    );
  }
}
