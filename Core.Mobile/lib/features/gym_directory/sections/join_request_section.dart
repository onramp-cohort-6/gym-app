import 'package:gymhive/kit/kit.dart';
import 'package:gymhive/l10n/generated/app_localizations.dart';
import 'package:material_symbols_icons/symbols.dart';
import 'package:material_ui/material_ui.dart';

/// What the send-request section of a gym profile can show.
sealed class JoinRequestView {
  const JoinRequestView();
}

class JoinRequestSignedOut extends JoinRequestView {
  const JoinRequestSignedOut({
    required this.onSignIn,
    required this.onCreateAccount,
  });

  final VoidCallback onSignIn;
  final VoidCallback onCreateAccount;
}

class JoinRequestComingSoon extends JoinRequestView {
  const JoinRequestComingSoon();
}

class JoinRequestLoading extends JoinRequestView {
  const JoinRequestLoading();
}

class JoinRequestLoadFailed extends JoinRequestView {
  const JoinRequestLoadFailed({required this.message, required this.onRetry});

  final String message;
  final VoidCallback onRetry;
}

class JoinRequestWaiting extends JoinRequestView {
  const JoinRequestWaiting({required this.onOpenRequests});

  final VoidCallback onOpenRequests;
}

class JoinRequestReady extends JoinRequestView {
  const JoinRequestReady({
    required this.isSending,
    required this.onSend,
    required this.onOpenRequests,
    this.errorMessage,
    this.onVerifyEmail,
  });

  final bool isSending;
  final VoidCallback onSend;
  final VoidCallback onOpenRequests;

  /// Why the last attempt was refused.
  final String? errorMessage;

  /// Set when the refusal was an unverified email.
  final VoidCallback? onVerifyEmail;
}

/// Asking to join the gym, under its profile.
class JoinRequestSection extends StatelessWidget {
  const JoinRequestSection({required this.view, super.key});

  final JoinRequestView view;

  @override
  Widget build(BuildContext context) {
    final l10n = AppLocalizations.of(context);
    final text = Theme.of(context).textTheme.bodyMedium;
    Widget requests(VoidCallback onPressed) => AppButton(
      label: l10n.screenJoinRequests,
      variant: AppButtonVariant.secondary,
      onPressed: onPressed,
    );
    return AppCard(
      child: Column(
        crossAxisAlignment: CrossAxisAlignment.stretch,
        spacing: AppSpacing.md,
        children: switch (view) {
          JoinRequestSignedOut(:final onSignIn, :final onCreateAccount) => [
            Text(l10n.joinRequestSignInMessage, style: text),
            AppButton(label: l10n.authSignIn, onPressed: onSignIn),
            AppButton(
              label: l10n.authCreateAccount,
              variant: AppButtonVariant.secondary,
              onPressed: onCreateAccount,
            ),
          ],
          JoinRequestComingSoon() => [
            const AppStateView.comingSoon(isCompact: true),
          ],
          JoinRequestLoading() => [const Center(child: AppSpinner())],
          JoinRequestLoadFailed(:final message, :final onRetry) => [
            AppStateView.error(
              message: message,
              onRetry: onRetry,
              isCompact: true,
            ),
          ],
          JoinRequestWaiting(:final onOpenRequests) => [
            AppBanner(message: l10n.joinRequestWaiting),
            requests(onOpenRequests),
          ],
          JoinRequestReady(
            :final isSending,
            :final onSend,
            :final onOpenRequests,
            :final errorMessage,
            :final onVerifyEmail,
          ) =>
            [
              if (errorMessage != null)
                AppBanner(message: errorMessage, status: AppStatus.error),
              if (onVerifyEmail != null)
                AppButton(
                  label: l10n.joinRequestVerifyEmail,
                  icon: Symbols.mail,
                  onPressed: onVerifyEmail,
                )
              else ...[
                Text(l10n.joinStaffReview, style: text),
                AppButton(
                  label: l10n.joinRequest,
                  isLoading: isSending,
                  onPressed: onSend,
                ),
              ],
              requests(onOpenRequests),
            ],
        },
      ),
    );
  }
}
