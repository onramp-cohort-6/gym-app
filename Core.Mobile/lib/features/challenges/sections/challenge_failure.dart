import 'package:gymhive/infrastructure/api/challenges_api.dart';
import 'package:gymhive/kit/kit.dart';
import 'package:gymhive/l10n/generated/app_localizations.dart';
import 'package:material_symbols_icons/symbols.dart';
import 'package:material_ui/material_ui.dart';

/// What a challenge page shows when it cannot be read.
class ChallengeFailure extends StatelessWidget {
  const ChallengeFailure({
    required this.error,
    required this.onRetry,
    super.key,
  });

  final Object error;
  final VoidCallback onRetry;

  @override
  Widget build(BuildContext context) {
    final error = this.error;
    if (error is ApiException) {
      if (error.isNotBuilt) return const AppStateView.comingSoon();
      if (error.kind == ApiFailureKind.network) {
        return AppStateView.offline(onRetry: onRetry);
      }
      if (error.status == 403) return const AppStateView.permissionDenied();
      if (error.status == 404) {
        return AppStateView.empty(
          icon: Symbols.emoji_events,
          title: AppLocalizations.of(context).challengeNotFound,
        );
      }
    }
    return AppStateView.error(onRetry: onRetry);
  }
}
