import 'package:gymhive/kit/kit.dart';
import 'package:gymhive/l10n/generated/app_localizations.dart';
import 'package:material_symbols_icons/symbols.dart';
import 'package:material_ui/material_ui.dart';

/// Invites the member to post. The card and its button do the same.
class CreatePostCard extends StatelessWidget {
  const CreatePostCard({required this.onCreate, super.key});

  final VoidCallback onCreate;

  @override
  Widget build(BuildContext context) {
    final l10n = AppLocalizations.of(context);
    return AppCard(
      onTap: onCreate,
      padding: const EdgeInsetsDirectional.all(AppSpacing.md),
      child: Row(
        spacing: AppSpacing.md,
        children: [
          const CircleAvatar(
            radius: 18,
            backgroundColor: AppColors.surfaceElevated,
            child: Icon(Symbols.person, color: AppColors.onSurfaceVariant),
          ),
          Expanded(
            child: Text(
              l10n.homeCreatePostPrompt,
              style: Theme.of(context).textTheme.bodyMedium
                  ?.copyWith(color: AppColors.onSurfaceVariant),
            ),
          ),
          AppButton(
            label: l10n.homeCreatePostButton,
            onPressed: onCreate,
            expand: false,
          ),
        ],
      ),
    );
  }
}
