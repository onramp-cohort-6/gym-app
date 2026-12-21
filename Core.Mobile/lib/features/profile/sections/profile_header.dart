import 'package:gymhive/features/profile/profile_models.dart';
import 'package:gymhive/kit/kit.dart';
import 'package:gymhive/l10n/generated/app_localizations.dart';
import 'package:material_ui/material_ui.dart';

/// Avatar, name, username, level and the Edit profile button.
class ProfileHeader extends StatelessWidget {
  const ProfileHeader({required this.profile, required this.onEdit, super.key});

  final MyProfile profile;
  final VoidCallback onEdit;

  @override
  Widget build(BuildContext context) {
    final l10n = AppLocalizations.of(context);
    final textTheme = Theme.of(context).textTheme;
    final avatar = profile.avatarUrl;
    return Padding(
      padding: const EdgeInsetsDirectional.symmetric(horizontal: AppSpacing.lg),
      child: Column(
        children: [
          AppAvatar(
            name: profile.displayName,
            image: avatar == null ? null : NetworkImage(avatar),
            size: 96,
          ),
          const SizedBox(height: AppSpacing.md),
          Text(profile.displayName, style: textTheme.headlineSmall),
          if (profile.username != null)
            Text('@${profile.username}', style: textTheme.bodyMedium),
          const SizedBox(height: AppSpacing.sm),
          AppStatusBadge(label: profile.levelName, status: AppStatus.accent),
          const SizedBox(height: AppSpacing.lg),
          AppButton(
            label: l10n.profileEdit,
            variant: AppButtonVariant.secondary,
            onPressed: onEdit,
          ),
        ],
      ),
    );
  }
}
