import 'package:gymhive/features/join_gym/join_gym_models.dart';
import 'package:gymhive/kit/kit.dart';
import 'package:gymhive/l10n/generated/app_localizations.dart';
import 'package:material_symbols_icons/symbols.dart';
import 'package:material_ui/material_ui.dart';

/// The gym a code belongs to, with the button that joins it.
class GymPreviewCard extends StatelessWidget {
  const GymPreviewCard({
    required this.preview,
    required this.isLoading,
    required this.onConfirm,
    super.key,
  });

  final GymPreview preview;
  final bool isLoading;
  final VoidCallback onConfirm;

  @override
  Widget build(BuildContext context) {
    final l10n = AppLocalizations.of(context);
    final textTheme = Theme.of(context).textTheme;
    final logo = preview.logoUrl;
    final address = preview.address;
    final description = preview.description;
    return AppCard(
      child: Column(
        crossAxisAlignment: CrossAxisAlignment.stretch,
        children: [
          Row(
            crossAxisAlignment: CrossAxisAlignment.start,
            children: [
              AppAvatar(
                name: preview.name,
                size: 56,
                image: logo == null ? null : NetworkImage(logo),
              ),
              const SizedBox(width: AppSpacing.md),
              Expanded(
                child: Column(
                  crossAxisAlignment: CrossAxisAlignment.start,
                  children: [
                    Text(
                      l10n.joinPreviewFound,
                      style: textTheme.labelSmall?.copyWith(
                        color: AppColors.accent,
                      ),
                    ),
                    const SizedBox(height: AppSpacing.xs),
                    Text(preview.name, style: textTheme.titleLarge),
                    if (address != null && address.isNotEmpty) ...[
                      const SizedBox(height: AppSpacing.xs),
                      Row(
                        crossAxisAlignment: CrossAxisAlignment.start,
                        children: [
                          const Icon(Symbols.location_on, size: 16),
                          const SizedBox(width: AppSpacing.xs),
                          Expanded(
                            child: Text(address, style: textTheme.bodySmall),
                          ),
                        ],
                      ),
                    ],
                  ],
                ),
              ),
            ],
          ),
          if (description != null && description.isNotEmpty) ...[
            const SizedBox(height: AppSpacing.md),
            Text(description, style: textTheme.bodyMedium),
          ],
          if (preview.requiresApproval) ...[
            const SizedBox(height: AppSpacing.md),
            Text(l10n.joinPreviewApproval, style: textTheme.bodySmall),
          ],
          const SizedBox(height: AppSpacing.lg),
          AppButton(
            label: preview.requiresApproval
                ? l10n.joinPreviewConfirmRequest
                : l10n.joinPreviewConfirm,
            isLoading: isLoading,
            onPressed: onConfirm,
          ),
        ],
      ),
    );
  }
}
