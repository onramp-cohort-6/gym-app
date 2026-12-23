import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:go_router/go_router.dart';
import 'package:gymhive/app/router.dart';
import 'package:gymhive/features/settings/sections/language_sheet.dart';
import 'package:gymhive/features/settings/settings_providers.dart';
import 'package:gymhive/kit/kit.dart';
import 'package:gymhive/l10n/generated/app_localizations.dart';
import 'package:material_symbols_icons/symbols.dart';
import 'package:material_ui/material_ui.dart';

/// The settings hub: account, preferences, gyms and sign out.
class SettingsPage extends ConsumerWidget {
  const SettingsPage({super.key});

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final l10n = AppLocalizations.of(context);
    final language = Localizations.localeOf(context).languageCode;

    Future<void> confirmSignOut() async {
      final ok = await showAppConfirmDialog(
        context,
        title: l10n.signOutTitle,
        message: l10n.signOutMessage,
        confirmLabel: l10n.signOut,
        isDestructive: true,
      );
      if (ok) await signOut(ref);
    }

    Widget row(
      IconData icon,
      String title,
      VoidCallback onTap, {
      String? hint,
    }) => AppListTile(
      title: title,
      subtitle: hint,
      leading: Icon(icon, color: AppColors.onSurfaceVariant),
      trailing: const Icon(Symbols.chevron_right),
      onTap: onTap,
    );

    return Scaffold(
      appBar: AppTopBar(title: l10n.screenSettings),
      body: SafeArea(
        top: false,
        child: ListView(
          padding: const EdgeInsetsDirectional.symmetric(
            vertical: AppSpacing.md,
          ),
          children: [
            _Heading(l10n.settingsAccount),
            row(
              Symbols.person,
              l10n.profileEdit,
              () => context.push(AppRoutes.editProfile),
            ),
            row(
              Symbols.security,
              l10n.screenAccountSecurity,
              () => context.push(AppRoutes.security),
            ),
            _Heading(l10n.settingsPreferences),
            row(
              Symbols.language,
              l10n.settingsLanguage,
              () => showLanguageSheet(context, ref),
              hint: language == 'ar' ? languageNameAr : languageNameEn,
            ),
            row(
              Symbols.lock,
              l10n.screenPrivacy,
              () => context.push(AppRoutes.privacy),
            ),
            _Heading(l10n.settingsGyms),
            row(
              Symbols.swap_horiz,
              l10n.screenGymSwitcher,
              () => context.push(AppRoutes.gymSwitcher),
            ),
            row(
              Symbols.add_business,
              l10n.switcherJoinAnother,
              () => context.push(AppRoutes.joinGym),
            ),
            row(
              Symbols.logout,
              l10n.screenLeaveGym,
              () => context.push(AppRoutes.leaveGym),
            ),
            _Heading(l10n.settingsOther),
            AppListTile(
              title: l10n.signOut,
              leading: const Icon(
                Symbols.power_settings_new,
                color: AppColors.error,
              ),
              onTap: confirmSignOut,
            ),
          ],
        ),
      ),
    );
  }
}

class _Heading extends StatelessWidget {
  const _Heading(this.text);

  final String text;

  @override
  Widget build(BuildContext context) => Padding(
    padding: const EdgeInsetsDirectional.fromSTEB(
      AppSpacing.lg,
      AppSpacing.lg,
      AppSpacing.lg,
      AppSpacing.xs,
    ),
    child: Text(
      text,
      style: Theme.of(context).textTheme.labelMedium!
          .copyWith(color: AppColors.onSurfaceVariant),
    ),
  );
}
