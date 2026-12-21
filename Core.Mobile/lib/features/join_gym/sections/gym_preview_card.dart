import 'package:gymhive/features/join_gym/join_gym_models.dart';
import 'package:gymhive/kit/kit.dart';
import 'package:gymhive/l10n/generated/app_localizations.dart';
import 'package:material_symbols_icons/symbols.dart';
import 'package:material_ui/material_ui.dart';

/// The gym behind the code, with the button that confirms joining it.
class GymPreviewCard extends StatelessWidget {
  const GymPreviewCard({
    required this.preview,
    required this.isJoining,
    required this.onConfirm,
    required this.onUseAnotherCode,
    super.key,
  });

  final JoinPreview preview;
  final bool isJoining;
  final VoidCallback onConfirm;
  final VoidCallback onUseAnotherCode;

  @override
  Widget build(BuildContext context) {
    final l10n = AppLocalizations.of(context);
    final textTheme = Theme.of(context).textTheme;
    final logo = preview.logoUrl;
    return Column(
      crossAxisAlignment: CrossAxisAlignment.stretch,
      children: [
        AppCard(
          child: Column(
            crossAxisAlignment: CrossAxisAlignment.start,
            children: [
              Row(
                children: [
                  AppAvatar(
                    name: preview.gymName,
                    image: logo == null ? null : NetworkImage(logo),
                    size: 56,
                  ),
                  const SizedBox(width: AppSpacing.md),
                  Expanded(
                    child: Column(
                      crossAxisAlignment: CrossAxisAlignment.start,
                      children: [
                        Text(l10n.joinClubFound, style: textTheme.labelMedium),
                        Text(preview.gymName, style: textTheme.titleLarge),
                      ],
                    ),
                  ),
                ],
              ),
              if (preview.address != null) ...[
                const SizedBox(height: AppSpacing.md),
                Row(
                  children: [
                    const Icon(
                      Symbols.location_on,
                      size: AppSizes.iconSm,
                      color: AppColors.onSurfaceVariant,
                    ),
                    const SizedBox(width: AppSpacing.xs),
                    Expanded(
                      child: Text(
                        preview.address!,
                        style: textTheme.bodyMedium,
                      ),
                    ),
                  ],
                ),
              ],
              if (preview.description != null) ...[
                const SizedBox(height: AppSpacing.md),
                Text(preview.description!, style: textTheme.bodyMedium),
              ],
              if (preview.codeKind == JoinCodeKind.member) ...[
                const SizedBox(height: AppSpacing.md),
                AppStatusBadge(
                  label: l10n.joinInvitedByMember,
                  status: AppStatus.accent,
                  icon: Symbols.person_add,
                ),
              ],
            ],
          ),
        ),
        if (preview.requiresApproval) ...[
          const SizedBox(height: AppSpacing.lg),
          AppBanner(message: l10n.joinStaffReview),
        ],
        const SizedBox(height: AppSpacing.xl),
        AppButton(
          label: preview.requiresApproval ? l10n.joinRequest : l10n.joinConfirm,
          isLoading: isJoining,
          onPressed: onConfirm,
        ),
        const SizedBox(height: AppSpacing.sm),
        AppButton(
          label: l10n.joinUseAnotherCode,
          variant: AppButtonVariant.secondary,
          onPressed: isJoining ? null : onUseAnotherCode,
        ),
      ],
    );
  }
}
