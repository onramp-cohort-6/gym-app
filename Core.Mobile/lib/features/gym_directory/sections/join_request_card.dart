import 'package:gymhive/features/gym_directory/join_requests_repository.dart';
import 'package:gymhive/kit/kit.dart';
import 'package:gymhive/l10n/generated/app_localizations.dart';
import 'package:intl/intl.dart';
import 'package:material_ui/material_ui.dart';

/// One waiting request with its cancel button.
class JoinRequestCard extends StatelessWidget {
  const JoinRequestCard({
    required this.request,
    required this.isCancelling,
    required this.onCancel,
    super.key,
  });

  final JoinRequest request;
  final bool isCancelling;
  final VoidCallback onCancel;

  @override
  Widget build(BuildContext context) {
    final l10n = AppLocalizations.of(context);
    final textTheme = Theme.of(context).textTheme;
    final language = Localizations.localeOf(context).languageCode;
    final date = (DateFormat.yMMMd(
      language,
    )..useNativeDigits = false).format(request.requestedAt.toLocal());
    final logo = request.logoUrl;
    return AppCard(
      child: Column(
        crossAxisAlignment: CrossAxisAlignment.stretch,
        spacing: AppSpacing.md,
        children: [
          Row(
            spacing: AppSpacing.md,
            children: [
              AppAvatar(
                name: request.gymName,
                image: logo == null ? null : NetworkImage(logo),
              ),
              Expanded(
                child: Column(
                  crossAxisAlignment: CrossAxisAlignment.start,
                  children: [
                    Text(request.gymName, style: textTheme.titleMedium),
                    Text(
                      switch (request.source) {
                        JoinRequestSource.directory =>
                          l10n.joinRequestsFromDirectory(date),
                        JoinRequestSource.code => l10n.joinRequestsFromCode(
                          date,
                        ),
                      },
                      style: textTheme.bodySmall!.copyWith(
                        color: AppColors.onSurfaceVariant,
                      ),
                    ),
                  ],
                ),
              ),
            ],
          ),
          AppButton(
            label: l10n.joinRequestsCancel,
            variant: AppButtonVariant.destructive,
            isLoading: isCancelling,
            onPressed: onCancel,
          ),
        ],
      ),
    );
  }
}
